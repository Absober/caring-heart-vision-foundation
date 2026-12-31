import hashlib
import json
import os
import random
import secrets
import smtplib
import sqlite3
import ssl
import time
import urllib.error
import urllib.parse
import urllib.request
from datetime import datetime, timedelta, timezone
from email.message import EmailMessage
from pathlib import Path
from typing import Any, Optional

from fastapi import FastAPI, HTTPException, Request, Response
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import HTMLResponse, JSONResponse, RedirectResponse

from .db import connect, init_db, resolve_db_path, seed_db
from .security import clean, hash_password, is_email, new_token, verify_password

app = FastAPI(title="Caring Heart Vision Foundation API")

app.add_middleware(
    CORSMiddleware,
    allow_origins=[
        "http://localhost:3000",
        "http://127.0.0.1:3000",
        "http://localhost:5099",
        "http://127.0.0.1:5099",
    ],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

DB_PATH = resolve_db_path()

# Optional GitHub OAuth for repository collaborators (no credentials in source)
GITHUB_CLIENT_ID = os.environ.get("GITHUB_CLIENT_ID", "").strip()
GITHUB_CLIENT_SECRET = os.environ.get("GITHUB_CLIENT_SECRET", "").strip()
GITHUB_ADMIN_REPO = os.environ.get("GITHUB_ADMIN_REPO", "Absober/caring-heart-vision-foundation").strip()
GITHUB_ADMIN_ALLOWLIST = {
    x.strip().lower()
    for x in os.environ.get("CHVF_ADMIN_GITHUB_USERS", "").split(",")
    if x.strip()
}
GITHUB_OAUTH_ENABLED = bool(GITHUB_CLIENT_ID and GITHUB_CLIENT_SECRET)
OAUTH_ORIGINS = {
    "http://localhost:3000",
    "http://127.0.0.1:3000",
    "http://localhost:5099",
    "http://127.0.0.1:5099",
}
if os.environ.get("CHVF_PUBLIC_ORIGIN", "").strip():
    OAUTH_ORIGINS.add(os.environ["CHVF_PUBLIC_ORIGIN"].strip().rstrip("/"))


def db() -> sqlite3.Connection:
    return connect(DB_PATH)


def ok(data: Any = None):
    return {"ok": True, "data": data}


def bad(message: str, status: int = 400):
    return JSONResponse({"ok": False, "message": message}, status_code=status)


def row_to_dict(row: sqlite3.Row) -> dict:
    return {k: row[k] for k in row.keys()}


def rows(conn: sqlite3.Connection, sql: str, params: tuple = ()) -> list[dict]:
    cur = conn.execute(sql, params)
    return [row_to_dict(r) for r in cur.fetchall()]


def one(conn: sqlite3.Connection, sql: str, params: tuple = ()) -> Optional[dict]:
    cur = conn.execute(sql, params)
    r = cur.fetchone()
    return row_to_dict(r) if r else None


def exec_sql(conn: sqlite3.Connection, sql: str, params: tuple = ()):
    cur = conn.execute(sql, params)
    conn.commit()
    return cur


def scalar(conn: sqlite3.Connection, sql: str, params: tuple = ()):
    return conn.execute(sql, params).fetchone()[0]


def ref(prefix: str) -> str:
    d = datetime.utcnow().strftime("%Y%m%d")
    return f"{prefix}-{d}-{random.randint(10000,99999)}"


def now_iso() -> str:
    return datetime.utcnow().strftime("%Y-%m-%d %H:%M:%S")


def get_user(request: Request, conn: sqlite3.Connection):
    sid = request.cookies.get("chvf_session")
    if not sid:
        return None
    r = one(
        conn,
        """SELECT u.id,u.name,u.email,u.role FROM sessions s JOIN users u ON u.id=s.user_id
           WHERE s.id=? AND s.expires_at > datetime('now') AND u.is_active=1""",
        (sid,),
    )
    return r


def require_admin(request: Request, conn: sqlite3.Connection):
    user = get_user(request, conn)
    if not user:
        return None, bad("Authentication required.", 401)
    return user, None


def check_csrf(request: Request, conn: sqlite3.Connection) -> bool:
    sid = request.cookies.get("chvf_session")
    header = request.headers.get("X-CSRF-Token", "")
    if not sid or not header:
        return False
    r = one(conn, "SELECT csrf_token FROM sessions WHERE id=? AND expires_at > datetime('now')", (sid,))
    if not r:
        return False
    token = r["csrf_token"] or ""
    return hmac_compare(token, header)


def hmac_compare(a: str, b: str) -> bool:
    import hmac as _h
    return _h.compare_digest(a.encode("utf-8"), b.encode("utf-8"))


def require_admin_post(request: Request, conn: sqlite3.Connection):
    user, err = require_admin(request, conn)
    if err:
        return None, err
    if not check_csrf(request, conn):
        return None, bad("Invalid CSRF token.", 403)
    return user, None


def audit(conn: sqlite3.Connection, user_id, action, entity, entity_id, details, ip):
    conn.execute(
        "INSERT INTO audit_logs(user_id,action,entity_type,entity_id,details,ip_address) VALUES(?,?,?,?,?,?)",
        (user_id, action, entity, str(entity_id) if entity_id is not None else "", details or "", ip or ""),
    )
    conn.commit()


async def body(request: Request) -> dict:
    try:
        data = await request.json()
        return data if isinstance(data, dict) else {}
    except Exception:
        return {}


def S(b: dict, k: str, max_len: int = 4000) -> str:
    return clean(str(b.get(k) or ""), max_len)


def I(b: dict, k: str) -> int:
    try:
        return int(float(b.get(k) or 0))
    except Exception:
        return 0


def F(b: dict, k: str):
    try:
        v = b.get(k)
        if v is None or v == "":
            return None
        return float(v)
    except Exception:
        return None


def Bflag(b: dict, k: str) -> int:
    v = b.get(k)
    if isinstance(v, bool):
        return 1 if v else 0
    if isinstance(v, (int, float)):
        return 1 if int(v) == 1 else 0
    s = str(v or "").strip().lower()
    return 1 if s in ("1", "true", "yes", "on") else 0


@app.on_event("startup")
def _startup():
    conn = db()
    try:
        init_db(conn)
        seed_db(conn)
    finally:
        conn.close()


# ---------- PUBLIC ----------
@app.get("/api/health")
def health():
    return ok({"status": "healthy", "time": datetime.utcnow().isoformat() + "Z"})


@app.get("/api/settings/public")
def settings_public():
    conn = db()
    try:
        rs = rows(conn, "SELECT key,value FROM site_settings")
        return ok({r["key"]: r["value"] for r in rs})
    finally:
        conn.close()


@app.get("/api/programs")
def programs():
    conn = db()
    try:
        return ok(rows(conn, """SELECT id,slug,title_en,title_sw,summary_en,summary_sw,description_en,description_sw,objectives_en,objectives_sw,target_en,target_sw,activities_en,activities_sw,image_url,status,sort_order
            FROM programs WHERE status='published' ORDER BY sort_order,id"""))
    finally:
        conn.close()


@app.get("/api/programs/{slug}")
def program_detail(slug: str):
    conn = db()
    try:
        p = one(conn, "SELECT * FROM programs WHERE slug=? AND status='published'", (slug,))
        return ok(p) if p else bad("Program not found.", 404)
    finally:
        conn.close()


@app.get("/api/projects")
def projects(status: Optional[str] = None, category: Optional[str] = None, year: Optional[int] = None):
    conn = db()
    try:
        sql = "SELECT * FROM projects WHERE 1=1"
        params = []
        if status:
            sql += " AND status=?"; params.append(status)
        if category:
            sql += " AND category=?"; params.append(category)
        if year:
            sql += " AND strftime('%Y', COALESCE(start_date, created_at))=?"; params.append(str(year))
        sql += " ORDER BY CASE status WHEN 'ongoing' THEN 1 WHEN 'planned' THEN 2 ELSE 3 END, COALESCE(start_date, created_at) DESC"
        return ok(rows(conn, sql, tuple(params)))
    finally:
        conn.close()


@app.get("/api/projects/{id:int}")
def project_detail(id: int):
    conn = db()
    try:
        p = one(conn, "SELECT * FROM projects WHERE id=?", (id,))
        if not p:
            return bad("Project not found.", 404)
        p["activities"] = rows(conn, "SELECT * FROM activities WHERE project_id=? ORDER BY activity_date DESC,id DESC", (id,))
        return ok(p)
    finally:
        conn.close()


@app.get("/api/events")
def events(status: Optional[str] = None):
    conn = db()
    try:
        sql = "SELECT * FROM events WHERE 1=1"
        params = []
        if status:
            sql += " AND status=?"; params.append(status)
        sql += " ORDER BY CASE WHEN status='upcoming' THEN 0 WHEN status='ongoing' THEN 1 ELSE 2 END, COALESCE(event_date, created_at) DESC"
        return ok(rows(conn, sql, tuple(params)))
    finally:
        conn.close()


@app.get("/api/events/{id:int}")
def event_detail(id: int):
    conn = db()
    try:
        e = one(conn, "SELECT * FROM events WHERE id=?", (id,))
        return ok(e) if e else bad("Event not found.", 404)
    finally:
        conn.close()


@app.post("/api/events/{id:int}/register")
async def event_register(id: int, request: Request):
    b = await body(request)
    full_name = S(b, "full_name", 120)
    email = S(b, "email", 120)
    phone = S(b, "phone", 60)
    note = S(b, "note", 1000)
    if len(full_name) < 2:
        return bad("Full name is required.")
    if not email and not phone:
        return bad("Email or phone is required.")
    if email and not is_email(email):
        return bad("Invalid email.")
    conn = db()
    try:
        ev = one(conn, "SELECT id FROM events WHERE id=?", (id,))
        if not ev:
            return bad("Event not found.", 404)
        exec_sql(conn, "INSERT INTO event_registrations(event_id,full_name,email,phone,note) VALUES(?,?,?,?,?)",
                 (id, full_name, email, phone, note))
        return ok({"message": "Registration received. We will contact you with details."})
    finally:
        conn.close()


@app.get("/api/news")
def news(limit: int = 20):
    limit = max(1, min(100, limit))
    conn = db()
    try:
        return ok(rows(conn, f"""SELECT id,title_en,title_sw,summary_en,summary_sw,body_en,body_sw,category,image_url,status,published_at,created_at
            FROM news WHERE status='published' ORDER BY COALESCE(published_at, created_at) DESC LIMIT {int(limit)}"""))
    finally:
        conn.close()


@app.get("/api/news/{id:int}")
def news_detail(id: int):
    conn = db()
    try:
        n = one(conn, "SELECT * FROM news WHERE id=? AND status='published'", (id,))
        return ok(n) if n else bad("News item not found.", 404)
    finally:
        conn.close()


@app.get("/api/stories")
def stories():
    conn = db()
    try:
        return ok(rows(conn, """SELECT id,title_en,title_sw,body_en,body_sw,image_url,published_at,created_at FROM stories
            WHERE status='published' AND consent_confirmed=1 AND safeguarding_reviewed=1 ORDER BY COALESCE(published_at,created_at) DESC"""))
    finally:
        conn.close()


@app.get("/api/media")
def media(kind: Optional[str] = None):
    conn = db()
    try:
        sql = "SELECT * FROM media WHERE public_visible=1"
        params = []
        if kind:
            sql += " AND kind=?"; params.append(kind)
        sql += " ORDER BY id DESC LIMIT 100"
        return ok(rows(conn, sql, tuple(params)))
    finally:
        conn.close()


@app.get("/api/impact")
def impact():
    conn = db()
    try:
        return ok(rows(conn, """SELECT id,label_en,label_sw,value,suffix,period,source,verification_status,public_visible,sort_order
            FROM impact_stats WHERE public_visible=1 AND verification_status IN ('verified','approved') ORDER BY sort_order,id"""))
    finally:
        conn.close()


@app.get("/api/leadership")
def leadership():
    conn = db()
    try:
        return ok(rows(conn, """SELECT id,full_name,position_en,position_sw,bio_en,bio_sw,responsibilities_en,responsibilities_sw,image_url,sort_order
            FROM leadership WHERE public_visible=1 ORDER BY sort_order,id"""))
    finally:
        conn.close()


@app.get("/api/reports")
def reports_public():
    conn = db()
    try:
        return ok(rows(conn, """SELECT id,title_en,title_sw,category,period,file_url,summary_en,summary_sw,published_at,created_at
            FROM reports WHERE public_visible=1 ORDER BY COALESCE(published_at,created_at) DESC"""))
    finally:
        conn.close()


@app.get("/api/products")
def products():
    conn = db()
    try:
        return ok(rows(conn, "SELECT * FROM products WHERE availability != 'hidden' ORDER BY id"))
    finally:
        conn.close()


@app.get("/api/products/{id:int}")
def product_detail(id: int):
    conn = db()
    try:
        p = one(conn, "SELECT * FROM products WHERE id=? AND availability!='hidden'", (id,))
        return ok(p) if p else bad("Product not found.", 404)
    finally:
        conn.close()
# ---------- PUBLIC FORM SUBMISSIONS ----------
@app.post("/api/contact")
async def contact(request: Request):
    b = await body(request)
    name = S(b, "full_name", 120)
    email = S(b, "email", 120)
    phone = S(b, "phone", 60)
    subject = S(b, "subject", 160)
    message = S(b, "message", 4000)
    if len(name) < 2:
        return bad("Full name is required.")
    if len(message) < 10:
        return bad("Please provide a message (at least 10 characters).")
    if email and not is_email(email):
        return bad("Invalid email address.")
    conn = db()
    try:
        exec_sql(conn, "INSERT INTO contact_messages(full_name,email,phone,subject,message) VALUES(?,?,?,?,?)",
                 (name, email, phone, subject, message))
        return ok({"message": "Thank you. Your message has been received. / Asante. Ujumbe wako umepokelewa."})
    finally:
        conn.close()


@app.post("/api/newsletter")
async def newsletter(request: Request):
    b = await body(request)
    email = S(b, "email", 120).lower()
    name = S(b, "name", 120)
    if not is_email(email):
        return bad("A valid email is required.")
    conn = db()
    try:
        try:
            exec_sql(conn, "INSERT INTO newsletter_subscribers(email,name) VALUES(?,?)", (email, name))
        except sqlite3.IntegrityError:
            pass
        return ok({"message": "Subscribed successfully. / Umejiunga kikamilifu."})
    finally:
        conn.close()


@app.post("/api/donations")
async def donations(request: Request):
    b = await body(request)
    kind = (S(b, "kind", 30).lower() or "pledge")
    if kind not in ("pledge", "inquiry", "evidence"):
        kind = "pledge"
    donor_name = S(b, "donor_name", 120)
    donor_email = S(b, "donor_email", 120)
    donor_phone = S(b, "donor_phone", 60)
    method = S(b, "method", 60)
    campaign = S(b, "campaign", 120)
    message = S(b, "message", 2000)
    evidence = S(b, "evidence_note", 2000)
    currency = S(b, "currency", 10) or "TZS"
    amount = F(b, "amount")
    if amount is not None and amount <= 0:
        amount = None
    if len(donor_name) < 2:
        return bad("Name is required.")
    if not donor_email and not donor_phone:
        return bad("Email or phone is required.")
    if donor_email and not is_email(donor_email):
        return bad("Invalid email address.")
    reference = ref("CHV-DON")
    conn = db()
    try:
        exec_sql(conn, """INSERT INTO donations(reference,kind,donor_name,donor_email,donor_phone,amount,currency,method,campaign,message,evidence_note,status)
            VALUES(?,?,?,?,?,?,?,?,?,?,?,'submitted')""",
            (reference, kind, donor_name, donor_email, donor_phone, amount, currency, method, campaign, message, evidence))
        return ok({"reference": reference, "message": "Thank you for your support. Your submission was received and will be reviewed by our team. / Asante kwa msaada wako. Ombi lako limepokelewa na litapitiwa na timu yetu."})
    finally:
        conn.close()


@app.post("/api/volunteers")
async def volunteers(request: Request):
    b = await body(request)
    name = S(b, "full_name", 120)
    email = S(b, "email", 120)
    phone = S(b, "phone", 60)
    location = S(b, "location", 120)
    interests = S(b, "interests", 500)
    skills = S(b, "skills", 1000)
    availability = S(b, "availability", 200)
    motivation = S(b, "motivation", 2000)
    consent = Bflag(b, "consent")
    if len(name) < 2:
        return bad("Full name is required.")
    if not email and not phone:
        return bad("Email or phone is required.")
    if email and not is_email(email):
        return bad("Invalid email.")
    if not consent:
        return bad("Please confirm consent to be contacted.")
    conn = db()
    try:
        exec_sql(conn, """INSERT INTO volunteers(full_name,email,phone,location,interests,skills,availability,motivation,consent)
            VALUES(?,?,?,?,?,?,?,?,?)""", (name, email, phone, location, interests, skills, availability, motivation, consent))
        return ok({"message": "Thank you for volunteering! We will review your application and contact you. / Asante kwa kujitolea!"})
    finally:
        conn.close()


@app.post("/api/partnerships")
async def partnerships(request: Request):
    b = await body(request)
    org = S(b, "organization_name", 160)
    person = S(b, "contact_person", 120)
    email = S(b, "email", 120)
    phone = S(b, "phone", 60)
    ptype = S(b, "partnership_type", 120)
    message = S(b, "message", 3000)
    consent = Bflag(b, "consent")
    if len(org) < 2:
        return bad("Organization or name is required.")
    if not email and not phone:
        return bad("Email or phone is required.")
    if email and not is_email(email):
        return bad("Invalid email.")
    if not consent:
        return bad("Please confirm consent to be contacted.")
    conn = db()
    try:
        exec_sql(conn, """INSERT INTO partnerships(organization_name,contact_person,email,phone,partnership_type,message,consent)
            VALUES(?,?,?,?,?,?,?)""", (org, person, email, phone, ptype, message, consent))
        return ok({"message": "Partnership inquiry received. We will get back to you. / Ombi la ushirikiano limepokelewa."})
    finally:
        conn.close()


@app.post("/api/orders")
async def orders(request: Request):
    b = await body(request)
    name = S(b, "customer_name", 120)
    email = S(b, "customer_email", 120)
    phone = S(b, "customer_phone", 60)
    location = S(b, "customer_location", 200)
    note = S(b, "note", 1000)
    if len(name) < 2:
        return bad("Name is required.")
    if not email and not phone:
        return bad("Email or phone is required.")
    if email and not is_email(email):
        return bad("Invalid email.")
    items_in = b.get("items")
    if not isinstance(items_in, list):
        return bad("Order items are required.")
    parsed = []
    for it in items_in:
        if not isinstance(it, dict):
            continue
        pid = int(it.get("product_id") or 0)
        qty = int(it.get("quantity") or 0)
        if pid > 0 and qty > 0:
            parsed.append((pid, max(1, min(100, qty))))
    if not parsed:
        return bad("Please select at least one product.")
    conn = db()
    try:
        resolved = []
        total = 0.0
        for pid, qty in parsed:
            p = one(conn, "SELECT id,name_en,price,currency,availability FROM products WHERE id=?", (pid,))
            if not p:
                return bad(f"Product {pid} not found.")
            if p["availability"] != "in_stock":
                return bad(f"Product '{p['name_en']}' is not available.")
            price = float(p["price"])
            total += price * qty
            resolved.append((p["id"], p["name_en"], price, qty))
        reference = ref("CHV-ORD")
        cur = conn.cursor()
        cur.execute("""INSERT INTO orders(reference,customer_name,customer_email,customer_phone,customer_location,note,total_amount,currency,status)
            VALUES(?,?,?,?,?,?,?, 'TZS','pending')""", (reference, name, email, phone, location, note, total))
        order_id = cur.lastrowid
        for pid, pname, price, qty in resolved:
            cur.execute("""INSERT INTO order_items(order_id,product_id,product_name,quantity,unit_price,line_total)
                VALUES(?,?,?,?,?,?)""", (order_id, pid, pname, qty, price, price * qty))
        conn.commit()
        return ok({"reference": reference, "total": total, "currency": "TZS", "message": "Order received. We will contact you to confirm payment and delivery. / Oda imepokelewa. Tutawasiliana nawe kuthibitisha malipo na uwasilishaji."})
    finally:
        conn.close()

# ---------- AUTH ----------
_LOOPBACK = {"127.0.0.1", "::1", "localhost", "testclient"}
_RESET_ATTEMPTS: dict[str, list[float]] = {}


def client_ip(request: Request) -> str:
    xff = request.headers.get("x-forwarded-for", "")
    if xff:
        return xff.split(",")[0].strip()
    return request.headers.get("x-real-ip", "").strip() or (request.client.host if request.client else "")


def is_local_request(request: Request) -> bool:
    """Only true when every hop is loopback and local code display is not disabled."""
    if os.environ.get("CHVF_DISABLE_LOCAL_RESET", "").strip().lower() in ("1", "true", "yes"):
        return False
    host = request.client.host if request.client else ""
    if host not in _LOOPBACK:
        return False
    forwarded = []
    for header in ("x-forwarded-for", "x-real-ip"):
        val = request.headers.get(header, "")
        forwarded.extend(p.strip() for p in val.split(",") if p.strip())
    return all(ip in _LOOPBACK for ip in forwarded)


def reset_rate_ok(email: str, ip: str) -> bool:
    now = time.time()
    key = (email + "|" + ip).lower()
    hits = [t for t in _RESET_ATTEMPTS.get(key, []) if now - t < 900]
    if len(hits) >= 5:
        _RESET_ATTEMPTS[key] = hits
        return False
    hits.append(now)
    _RESET_ATTEMPTS[key] = hits
    if len(_RESET_ATTEMPTS) > 500:
        for k, v in list(_RESET_ATTEMPTS.items()):
            if not [t for t in v if now - t < 900]:
                _RESET_ATTEMPTS.pop(k, None)
    return True


def send_reset_email(to_email: str, token: str, ip: str) -> bool:
    host = os.environ.get("SMTP_HOST", "").strip()
    if not host:
        return False
    user = os.environ.get("SMTP_USER", "").strip()
    password = os.environ.get("SMTP_PASS", "").strip()
    sender = os.environ.get("SMTP_FROM", "").strip() or user or "no-reply@caringheartvision.org"
    port = int(os.environ.get("SMTP_PORT", "587") or "587")
    use_ssl = os.environ.get("SMTP_SSL", "").strip().lower() in ("1", "true", "yes")
    use_tls = os.environ.get("SMTP_TLS", "1").strip().lower() not in ("0", "false", "no")
    msg = EmailMessage()
    msg["Subject"] = "Caring Heart Vision Foundation - Admin Password Reset"
    msg["From"] = sender
    msg["To"] = to_email
    msg.set_content(
        "A password reset was requested for your Caring Heart Vision Foundation administrator account.\n\n"
        f"One-time reset code: {token}\n"
        "This code expires in 30 minutes and can be used only once.\n"
        "Enter it on the Admin Portal's 'Forgot password?' screen along with your new password (minimum 10 characters).\n\n"
        "If you did not request this, you can ignore this message.\n\n"
        "--- Kiswahili ---\n"
        "Ombi la kuweka upya nenosiri la akaunti ya msimamizi wa Caring Heart Vision Foundation liliwasilishwa.\n\n"
        f"Msimbo wa mara moja: {token}\n"
        "Msimbo huu unamalizika baada ya dakika 30 na unaweza kutumika mara moja tu.\n"
        "Weka msimbo huu kwenye ukurasa wa 'Umesahau nenosiri?' pamoja na nenosiri lako jipya (angalau vibambo 10).\n\n"
        "Ikiwa hukuomba hii, unaweza kupuuza ujumbe huu.\n"
    )
    try:
        if use_ssl:
            with smtplib.SMTP_SSL(host, port, timeout=10, context=ssl.create_default_context()) as smtp:
                if user:
                    smtp.login(user, password)
                smtp.send_message(msg)
        else:
            with smtplib.SMTP(host, port, timeout=10) as smtp:
                if use_tls:
                    smtp.starttls(context=ssl.create_default_context())
                if user:
                    smtp.login(user, password)
                smtp.send_message(msg)
        return True
    except Exception as e:
        print(f"[password-reset] Email delivery failed: {type(e).__name__}")
        return False


@app.get("/api/auth/status")
def auth_status():
    conn = db()
    try:
        count = int(scalar(conn, "SELECT COUNT(*) FROM users"))
        return ok({
            "hasUsers": count > 0,
            "githubOAuth": GITHUB_OAUTH_ENABLED,
            "githubRepo": GITHUB_ADMIN_REPO,
        })
    finally:
        conn.close()


def _oauth_redirect_uri(request: Request) -> str:
    configured = os.environ.get("CHVF_OAUTH_REDIRECT_URI", "").strip()
    if configured:
        return configured
    origin = (request.headers.get("origin") or "").strip().rstrip("/")
    if origin not in OAUTH_ORIGINS:
        referer = (request.headers.get("referer") or "").strip()
        parsed = urllib.parse.urlparse(referer)
        candidate = (parsed.scheme + "://" + parsed.netloc).rstrip("/") if parsed.scheme and parsed.netloc else ""
        if candidate in OAUTH_ORIGINS:
            origin = candidate
    if origin in OAUTH_ORIGINS:
        return origin + "/api/auth/github/callback"
    return str(request.base_url).rstrip("/") + "/api/auth/github/callback"


def _github_http(url: str, token: str = "", data: Optional[dict] = None, method: Optional[str] = None):
    headers = {"Accept": "application/json", "User-Agent": "chvf-admin"}
    payload = None
    if data is not None:
        payload = urllib.parse.urlencode(data).encode("utf-8")
        headers["Content-Type"] = "application/x-www-form-urlencoded"
    if token:
        headers["Authorization"] = "Bearer " + token
    req = urllib.request.Request(url, data=payload, headers=headers, method=method or ("POST" if data is not None else "GET"))
    try:
        with urllib.request.urlopen(req, timeout=10) as resp:
            raw = resp.read().decode("utf-8", "replace")
            parsed = json.loads(raw) if raw.strip().startswith(("{", "[")) else None
            return int(resp.status), parsed
    except urllib.error.HTTPError as exc:
        return int(exc.code), None
    except Exception:
        return 0, None


def _auth_page(title: str, message: str, success: bool = False) -> HTMLResponse:
    color = "#1f6a3a" if success else "#a12a2a"
    html = (
        '<!doctype html><html lang="en"><head><meta charset="utf-8">'
        '<meta name="viewport" content="width=device-width,initial-scale=1">'
        '<title>CHVF Admin Portal</title>'
        '<link rel="stylesheet" href="/css/styles.css">'
        '</head><body class="login-shell"><div class="login-card">'
        '<div class="brand"><div class="brand-mark" aria-hidden="true">♥</div>'
        '<div class="brand-name">Caring Heart Vision<span>Admin Portal</span></div></div>'
        f'<h1 style="font-size:1.5rem;color:{color}">{title}</h1>'
        f'<p>{message}</p>'
        '<div class="form-actions"><a class="btn btn-primary" href="/admin">Back to Admin Portal</a></div>'
        '</div></body></html>'
    )
    resp = HTMLResponse(html, status_code=200 if success else 403)
    resp.delete_cookie("chvf_oauth_state", path="/")
    return resp


@app.get("/api/auth/github/start")
def github_auth_start(request: Request):
    if not GITHUB_OAUTH_ENABLED:
        return bad("GitHub sign-in is not configured on this server.", 503)
    state = new_token()
    params = urllib.parse.urlencode({
        "client_id": GITHUB_CLIENT_ID,
        "redirect_uri": _oauth_redirect_uri(request),
        "scope": "read:user",
        "state": state,
    })
    resp = RedirectResponse("https://github.com/login/oauth/authorize?" + params, status_code=302)
    resp.set_cookie("chvf_oauth_state", state, httponly=True, samesite="lax", max_age=600, path="/")
    return resp


@app.get("/api/auth/github/callback")
def github_auth_callback(request: Request, code: str = "", state: str = "", error: str = ""):
    if not GITHUB_OAUTH_ENABLED:
        return bad("GitHub sign-in is not configured on this server.", 503)
    if error:
        return _auth_page("Sign-in cancelled", "GitHub authorization was not completed.")
    expected = request.cookies.get("chvf_oauth_state", "")
    if not state or not expected or not hmac_compare(expected, state):
        return _auth_page("Sign-in failed", "Invalid or expired sign-in state. Please try again.")
    if not code:
        return _auth_page("Sign-in failed", "No authorization code was received from GitHub.")

    status, token_data = _github_http("https://github.com/login/oauth/access_token", data={
        "client_id": GITHUB_CLIENT_ID,
        "client_secret": GITHUB_CLIENT_SECRET,
        "code": code,
        "redirect_uri": _oauth_redirect_uri(request),
    })
    token = str((token_data or {}).get("access_token") or "")
    if status != 200 or not token:
        return _auth_page("Sign-in failed", "Could not complete GitHub authorization.")

    status, gh_user = _github_http("https://api.github.com/user", token=token)
    login = str((gh_user or {}).get("login") or "").strip().lower()
    if status != 200 or not login:
        return _auth_page("Sign-in failed", "Could not read your GitHub account.")

    if GITHUB_ADMIN_ALLOWLIST and login not in GITHUB_ADMIN_ALLOWLIST:
        return _auth_page("Access denied", "This GitHub account is not on the administrator allowlist.")

    collaborator_path = urllib.parse.quote(GITHUB_ADMIN_REPO, safe="/") + "/collaborators/" + urllib.parse.quote(login, safe="")
    collab_status, _ = _github_http("https://api.github.com/repos/" + collaborator_path, token=token)
    if collab_status != 204:
        return _auth_page("Access denied", "Admin access is limited to collaborators of " + GITHUB_ADMIN_REPO + ".")

    conn = db()
    try:
        user = one(conn, "SELECT id,name,email,role,is_active FROM users WHERE github_login=?", (login,))
        if not user:
            email = str((gh_user or {}).get("email") or "").strip().lower()
            if not email or not is_email(email):
                email = f"{login}@users.noreply.github.com"
            existing = one(conn, "SELECT id,name,email,role,is_active FROM users WHERE email=?", (email,))
            if existing:
                user = existing
                exec_sql(conn, "UPDATE users SET github_login=? WHERE id=?", (login, user["id"]))
            else:
                name = clean(str((gh_user or {}).get("name") or login), 120) or login
                exec_sql(conn,
                         "INSERT INTO users(name,email,password_hash,role,github_login) VALUES(?,?,?,?,?)",
                         (name, email, hash_password(new_token()), "chairperson", login))
                user = one(conn, "SELECT id,name,email,role,is_active FROM users WHERE github_login=?", (login,))
        if not user or not int(user["is_active"]):
            return _auth_page("Access denied", "This administrator account is disabled.")

        sid = new_token()
        csrf = new_token()
        expires = (datetime.utcnow() + timedelta(hours=8)).strftime("%Y-%m-%d %H:%M:%S")
        exec_sql(conn, "INSERT INTO sessions(id,user_id,csrf_token,expires_at) VALUES(?,?,?,?)",
                 (sid, user["id"], csrf, expires))
        audit(conn, user["id"], "auth.github_login", "user", str(user["id"]),
              "GitHub collaborator signed in (" + login + ")",
              request.client.host if request.client else "")
        resp = RedirectResponse("/admin", status_code=302)
        resp.set_cookie("chvf_session", sid, httponly=True, samesite="lax", max_age=8 * 3600, path="/")
        resp.delete_cookie("chvf_oauth_state", path="/")
        return resp
    finally:
        conn.close()


@app.post("/api/auth/setup")
async def auth_setup(request: Request):
    b = await body(request)
    name = S(b, "name", 120)
    email = S(b, "email", 120).lower()
    password = str(b.get("password") or "")
    role = S(b, "role", 30).lower() or "founder"
    if role not in ("founder", "chairperson"):
        role = "founder"
    if len(name) < 2 or not is_email(email) or len(password) < 10:
        return bad("Name, valid email, and password (min 10 chars) are required.")
    conn = db()
    try:
        count = int(scalar(conn, "SELECT COUNT(*) FROM users"))
        if count > 0:
            return bad("Setup already completed.", 409)
        conn.execute("INSERT INTO users(name,email,password_hash,role) VALUES(?,?,?,?)",
                     (name, email, hash_password(password), role))
        conn.commit()
        audit(conn, None, "setup.create_admin", "user", "", "Initial founder account created", request.client.host if request.client else "")
        return ok({"message": "Administrator account created. You can now sign in."})
    finally:
        conn.close()


@app.post("/api/auth/login")
async def auth_login(request: Request):
    b = await body(request)
    email = S(b, "email", 120).lower()
    password = str(b.get("password") or "")
    conn = db()
    try:
        user = one(conn, "SELECT id,name,email,password_hash,role,is_active FROM users WHERE email=?", (email,))
        if not user or not int(user["is_active"]):
            return bad("Invalid credentials.", 401)
        if not verify_password(password, user["password_hash"]):
            return bad("Invalid credentials.", 401)
        sid = new_token()
        csrf = new_token()
        expires = (datetime.utcnow() + timedelta(hours=8)).strftime("%Y-%m-%d %H:%M:%S")
        exec_sql(conn, "INSERT INTO sessions(id,user_id,csrf_token,expires_at) VALUES(?,?,?,?)", (sid, user["id"], csrf, expires))
        audit(conn, user["id"], "auth.login", "user", str(user["id"]), "Admin signed in", request.client.host if request.client else "")
        resp = JSONResponse({"ok": True, "data": {"user": {"id": user["id"], "name": user["name"], "email": user["email"], "role": user["role"]}, "csrf": csrf}})
        resp.set_cookie("chvf_session", sid, httponly=True, samesite="lax", max_age=8*3600, path="/")
        return resp
    finally:
        conn.close()


@app.post("/api/auth/logout")
async def auth_logout(request: Request):
    sid = request.cookies.get("chvf_session")
    conn = db()
    try:
        user = get_user(request, conn)
        if sid:
            exec_sql(conn, "DELETE FROM sessions WHERE id=?", (sid,))
        if user:
            audit(conn, user["id"], "auth.logout", "user", str(user["id"]), "Signed out", request.client.host if request.client else "")
        resp = JSONResponse({"ok": True, "data": {"message": "Signed out."}})
        resp.delete_cookie("chvf_session", path="/")
        return resp
    finally:
        conn.close()


@app.get("/api/auth/me")
def auth_me(request: Request):
    conn = db()
    try:
        user = get_user(request, conn)
        if not user:
            return bad("Not authenticated.", 401)
        sid = request.cookies.get("chvf_session")
        csrf = one(conn, "SELECT csrf_token FROM sessions WHERE id=?", (sid,))
        return ok({"user": user, "csrf": (csrf["csrf_token"] if csrf else "")})
    finally:
        conn.close()


@app.post("/api/auth/password-reset/request")
async def auth_password_reset_request(request: Request):
    b = await body(request)
    email = S(b, "email", 120).lower()
    ip = client_ip(request)
    if not is_email(email):
        return bad("Enter a valid administrator email address.")
    if not reset_rate_ok(email, ip):
        return bad("Too many reset requests. Please wait a few minutes and try again.", 429)
    conn = db()
    try:
        user = one(conn, "SELECT id,name,email,is_active FROM users WHERE email=?", (email,))
        emailed = False
        local_code = ""
        if user and int(user["is_active"]):
            token = secrets.token_urlsafe(32)
            token_hash = hashlib.sha256(token.encode("utf-8")).hexdigest()
            expires = (datetime.utcnow() + timedelta(minutes=30)).strftime("%Y-%m-%d %H:%M:%S")
            exec_sql(conn, "UPDATE password_reset_tokens SET used_at=? WHERE user_id=? AND used_at IS NULL", (now_iso(), user["id"]))
            exec_sql(conn, "INSERT INTO password_reset_tokens(user_id,token_hash,expires_at,ip) VALUES(?,?,?,?)",
                     (user["id"], token_hash, expires, ip))
            audit(conn, user["id"], "auth.reset_requested", "user", str(user["id"]), "Password reset code issued", ip)
            emailed = send_reset_email(user["email"], token, ip)
            if not emailed and is_local_request(request):
                local_code = token
        message = ("If an administrator account exists for that email, a one-time reset code has been issued. "
                   "/ Ikiakaunti ya msimamizi ipo kwa barua pepe hiyo, msimbo wa mara moja umetolewa.")
        if local_code:
            message += " Email delivery is not configured, so your code is shown below (local access only)."
        return ok({"message": message, "emailSent": emailed, "localCode": local_code})
    finally:
        conn.close()


@app.post("/api/auth/password-reset/confirm")
async def auth_password_reset_confirm(request: Request):
    b = await body(request)
    email = S(b, "email", 120).lower()
    token = S(b, "token", 200)
    password = str(b.get("new_password") or "")
    if not is_email(email) or not token or len(password) < 10:
        return bad("Valid email, reset code, and new password (minimum 10 characters) are required.")
    token_hash = hashlib.sha256(token.encode("utf-8")).hexdigest()
    conn = db()
    try:
        row = one(conn, """SELECT t.id,t.user_id,t.expires_at,t.used_at,u.email,u.is_active
                          FROM password_reset_tokens t JOIN users u ON u.id=t.user_id
                          WHERE t.token_hash=?""", (token_hash,))
        if (not row or row["used_at"] or row["expires_at"] <= now_iso()
                or not int(row["is_active"]) or row["email"].lower() != email):
            return bad("Invalid or expired reset code. Please request a new one.", 400)
        exec_sql(conn, "UPDATE users SET password_hash=?, updated_at=? WHERE id=?",
                 (hash_password(password), now_iso(), row["user_id"]))
        exec_sql(conn, "UPDATE password_reset_tokens SET used_at=? WHERE user_id=? AND used_at IS NULL",
                 (now_iso(), row["user_id"]))
        exec_sql(conn, "DELETE FROM sessions WHERE user_id=?", (row["user_id"],))
        audit(conn, row["user_id"], "auth.password_reset", "user", str(row["user_id"]),
              "Password reset completed with one-time code", client_ip(request))
        return ok({"message": "Password updated. You can now sign in. / Nenosiri limebadilishwa. Unaweza kuingia sasa."})
    finally:
        conn.close()


# ---------- ADMIN ----------
@app.get("/api/admin/stats")
def admin_stats(request: Request):
    conn = db()
    try:
        user, err = require_admin(request, conn)
        if err: return err
        def c(q, p=()):
            return int(scalar(conn, q, p))
        return ok({
            "donations": c("SELECT COUNT(*) FROM donations"),
            "donations_pending": c("SELECT COUNT(*) FROM donations WHERE status='submitted'"),
            "donations_verified": c("SELECT COUNT(*) FROM donations WHERE status IN ('verified','approved')"),
            "volunteers": c("SELECT COUNT(*) FROM volunteers"),
            "volunteers_pending": c("SELECT COUNT(*) FROM volunteers WHERE status='pending'"),
            "partnerships": c("SELECT COUNT(*) FROM partnerships"),
            "partnerships_pending": c("SELECT COUNT(*) FROM partnerships WHERE status='pending'"),
            "messages": c("SELECT COUNT(*) FROM contact_messages"),
            "messages_new": c("SELECT COUNT(*) FROM contact_messages WHERE status='new'"),
            "orders": c("SELECT COUNT(*) FROM orders"),
            "orders_pending": c("SELECT COUNT(*) FROM orders WHERE status='pending'"),
            "projects_active": c("SELECT COUNT(*) FROM projects WHERE status IN ('planned','ongoing')"),
            "projects_completed": c("SELECT COUNT(*) FROM projects WHERE status='completed'"),
            "events_upcoming": c("SELECT COUNT(*) FROM events WHERE status='upcoming'"),
            "subscribers": c("SELECT COUNT(*) FROM newsletter_subscribers WHERE status='active'"),
        })
    finally:
        conn.close()


def admin_list(request: Request, sql: str, params: tuple = ()):
    conn = db()
    try:
        user, err = require_admin(request, conn)
        if err: return err
        return ok(rows(conn, sql, params))
    finally:
        conn.close()


@app.get("/api/admin/donations")
def admin_donations(request: Request): return admin_list(request, "SELECT * FROM donations ORDER BY created_at DESC LIMIT 500")

@app.get("/api/admin/volunteers")
def admin_volunteers(request: Request): return admin_list(request, "SELECT * FROM volunteers ORDER BY created_at DESC LIMIT 500")

@app.get("/api/admin/partnerships")
def admin_partnerships(request: Request): return admin_list(request, "SELECT * FROM partnerships ORDER BY created_at DESC LIMIT 500")

@app.get("/api/admin/contacts")
def admin_contacts(request: Request): return admin_list(request, "SELECT * FROM contact_messages ORDER BY created_at DESC LIMIT 500")

@app.get("/api/admin/newsletter")
def admin_newsletter(request: Request): return admin_list(request, "SELECT * FROM newsletter_subscribers ORDER BY created_at DESC LIMIT 1000")

@app.get("/api/admin/orders")
def admin_orders(request: Request):
    conn = db()
    try:
        user, err = require_admin(request, conn)
        if err: return err
        orders = rows(conn, "SELECT * FROM orders ORDER BY created_at DESC LIMIT 500")
        for o in orders:
            o["items"] = rows(conn, "SELECT * FROM order_items WHERE order_id=?", (o["id"],))
        return ok(orders)
    finally:
        conn.close()

@app.get("/api/admin/audit")
def admin_audit(request: Request):
    return admin_list(request, """SELECT a.*, u.name as user_name, u.email as user_email FROM audit_logs a LEFT JOIN users u ON u.id=a.user_id ORDER BY a.created_at DESC LIMIT 300""")

@app.get("/api/admin/programs")
def admin_programs(request: Request): return admin_list(request, "SELECT * FROM programs ORDER BY sort_order,id")
@app.get("/api/admin/projects")
def admin_projects(request: Request): return admin_list(request, "SELECT * FROM projects ORDER BY created_at DESC")
@app.get("/api/admin/events")
def admin_events(request: Request): return admin_list(request, "SELECT * FROM events ORDER BY created_at DESC")
@app.get("/api/admin/news")
def admin_news(request: Request): return admin_list(request, "SELECT * FROM news ORDER BY created_at DESC")
@app.get("/api/admin/stories")
def admin_stories(request: Request): return admin_list(request, "SELECT * FROM stories ORDER BY created_at DESC")
@app.get("/api/admin/media")
def admin_media(request: Request): return admin_list(request, "SELECT * FROM media ORDER BY created_at DESC")
@app.get("/api/admin/products")
def admin_products(request: Request): return admin_list(request, "SELECT * FROM products ORDER BY id DESC")
@app.get("/api/admin/impact")
def admin_impact(request: Request): return admin_list(request, "SELECT * FROM impact_stats ORDER BY sort_order,id")
@app.get("/api/admin/leadership")
def admin_leadership(request: Request): return admin_list(request, "SELECT * FROM leadership ORDER BY sort_order,id")
@app.get("/api/admin/reports")
def admin_reports(request: Request): return admin_list(request, "SELECT * FROM reports ORDER BY created_at DESC")
@app.get("/api/admin/settings")
def admin_settings(request: Request): return admin_list(request, "SELECT key,value,updated_at FROM site_settings ORDER BY key")
@app.get("/api/admin/users")
def admin_users(request: Request): return admin_list(request, "SELECT id,name,email,role,is_active,created_at FROM users ORDER BY created_at DESC")
@app.get("/api/admin/event-registrations")
def admin_event_registrations(request: Request):
    return admin_list(request, """SELECT r.*, e.title_en as event_title FROM event_registrations r JOIN events e ON e.id=r.event_id ORDER BY r.created_at DESC LIMIT 500""")

# ---------- ADMIN MUTATIONS ----------

def _require_post(request, conn):
    return require_admin_post(request, conn)

@app.post("/api/admin/settings")
async def admin_settings_update(request: Request):
    b = await body(request)
    conn = db()
    try:
        user, err = _require_post(request, conn)
        if err: return err
        for k, v in b.items():
            key = clean(str(k), 80)
            val = clean(str(v) if v is not None else "", 4000)
            if not key: continue
            conn.execute("""INSERT INTO site_settings(key,value,updated_at) VALUES(?,?,datetime('now'))
                ON CONFLICT(key) DO UPDATE SET value=excluded.value, updated_at=datetime('now')""", (key, val))
        conn.commit()
        audit(conn, user["id"], "settings.update", "settings", "", "Updated settings", request.client.host if request.client else "")
        return ok({"message": "Settings saved."})
    finally:
        conn.close()

# Programs
@app.post("/api/admin/programs")
async def admin_program_create(request: Request):
    b = await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("""INSERT INTO programs(slug,title_en,title_sw,summary_en,summary_sw,description_en,description_sw,objectives_en,objectives_sw,target_en,target_sw,activities_en,activities_sw,image_url,status,sort_order)
            VALUES(?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)""",
            (S(b,"slug",120),S(b,"title_en",200),S(b,"title_sw",200),S(b,"summary_en"),S(b,"summary_sw"),S(b,"description_en"),S(b,"description_sw"),S(b,"objectives_en"),S(b,"objectives_sw"),S(b,"target_en"),S(b,"target_sw"),S(b,"activities_en"),S(b,"activities_sw"),S(b,"image_url",500),S(b,"status",30) or "draft",I(b,"sort_order")))
        conn.commit(); audit(conn,user["id"],"program.create","program","",S(b,"title_en",200),request.client.host if request.client else ""); return ok({"message":"Program created."})
    finally: conn.close()

@app.put("/api/admin/programs/{id:int}")
async def admin_program_update(id:int, request: Request):
    b = await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("""UPDATE programs SET slug=?,title_en=?,title_sw=?,summary_en=?,summary_sw=?,description_en=?,description_sw=?,objectives_en=?,objectives_sw=?,target_en=?,target_sw=?,activities_en=?,activities_sw=?,image_url=?,status=?,sort_order=?,updated_at=datetime('now') WHERE id=?""",
            (S(b,"slug",120),S(b,"title_en",200),S(b,"title_sw",200),S(b,"summary_en"),S(b,"summary_sw"),S(b,"description_en"),S(b,"description_sw"),S(b,"objectives_en"),S(b,"objectives_sw"),S(b,"target_en"),S(b,"target_sw"),S(b,"activities_en"),S(b,"activities_sw"),S(b,"image_url",500),S(b,"status",30) or "draft",I(b,"sort_order"),id))
        conn.commit(); audit(conn,user["id"],"program.update","program",id,S(b,"title_en",200),request.client.host if request.client else ""); return ok({"message":"Program updated."})
    finally: conn.close()

@app.delete("/api/admin/programs/{id:int}")
def admin_program_delete(id:int, request: Request):
    conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("DELETE FROM programs WHERE id=?",(id,)); conn.commit(); audit(conn,user["id"],"program.delete","program",id,"",request.client.host if request.client else ""); return ok({"message":"Deleted."})
    finally: conn.close()

# Projects
@app.post("/api/admin/projects")
async def admin_project_create(request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("""INSERT INTO projects(title_en,title_sw,summary_en,summary_sw,description_en,description_sw,category,status,location,start_date,end_date,budget_amount,budget_currency,budget_public,outcomes_en,outcomes_sw,image_url,report_url)
            VALUES(?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)""",
            (S(b,"title_en",200),S(b,"title_sw",200),S(b,"summary_en"),S(b,"summary_sw"),S(b,"description_en"),S(b,"description_sw"),S(b,"category",60) or "general",S(b,"status",30) or "planned",S(b,"location",160) or "Mbeya, Tanzania",S(b,"start_date",30) or None,S(b,"end_date",30) or None,F(b,"budget_amount"),S(b,"budget_currency",10) or "TZS",I(b,"budget_public"),S(b,"outcomes_en"),S(b,"outcomes_sw"),S(b,"image_url",500),S(b,"report_url",500)))
        conn.commit(); audit(conn,user["id"],"project.create","project","",S(b,"title_en",200),request.client.host if request.client else ""); return ok({"message":"Project created."})
    finally: conn.close()

@app.put("/api/admin/projects/{id:int}")
async def admin_project_update(id:int, request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("""UPDATE projects SET title_en=?,title_sw=?,summary_en=?,summary_sw=?,description_en=?,description_sw=?,category=?,status=?,location=?,start_date=?,end_date=?,budget_amount=?,budget_currency=?,budget_public=?,outcomes_en=?,outcomes_sw=?,image_url=?,report_url=?,updated_at=datetime('now') WHERE id=?""",
            (S(b,"title_en",200),S(b,"title_sw",200),S(b,"summary_en"),S(b,"summary_sw"),S(b,"description_en"),S(b,"description_sw"),S(b,"category",60) or "general",S(b,"status",30) or "planned",S(b,"location",160),S(b,"start_date",30) or None,S(b,"end_date",30) or None,F(b,"budget_amount"),S(b,"budget_currency",10) or "TZS",I(b,"budget_public"),S(b,"outcomes_en"),S(b,"outcomes_sw"),S(b,"image_url",500),S(b,"report_url",500),id))
        conn.commit(); audit(conn,user["id"],"project.update","project",id,S(b,"title_en",200),request.client.host if request.client else ""); return ok({"message":"Project updated."})
    finally: conn.close()

@app.delete("/api/admin/projects/{id:int}")
def admin_project_delete(id:int, request: Request):
    conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("DELETE FROM projects WHERE id=?",(id,)); conn.commit(); audit(conn,user["id"],"project.delete","project",id,"",request.client.host if request.client else ""); return ok({"message":"Deleted."})
    finally: conn.close()

# Events
@app.post("/api/admin/events")
async def admin_event_create(request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("""INSERT INTO events(title_en,title_sw,description_en,description_sw,category,location,event_date,end_date,capacity,status,image_url)
            VALUES(?,?,?,?,?,?,?,?,?,?,?)""",
            (S(b,"title_en",200),S(b,"title_sw",200),S(b,"description_en"),S(b,"description_sw"),S(b,"category",60) or "event",S(b,"location",160) or "Mbeya, Tanzania",S(b,"event_date",30) or None,S(b,"end_date",30) or None,(I(b,"capacity") or None),S(b,"status",30) or "upcoming",S(b,"image_url",500)))
        conn.commit(); audit(conn,user["id"],"event.create","event","",S(b,"title_en",200),request.client.host if request.client else ""); return ok({"message":"Event created."})
    finally: conn.close()

@app.put("/api/admin/events/{id:int}")
async def admin_event_update(id:int, request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("""UPDATE events SET title_en=?,title_sw=?,description_en=?,description_sw=?,category=?,location=?,event_date=?,end_date=?,capacity=?,status=?,image_url=? WHERE id=?""",
            (S(b,"title_en",200),S(b,"title_sw",200),S(b,"description_en"),S(b,"description_sw"),S(b,"category",60) or "event",S(b,"location",160),S(b,"event_date",30) or None,S(b,"end_date",30) or None,(I(b,"capacity") or None),S(b,"status",30) or "upcoming",S(b,"image_url",500),id))
        conn.commit(); audit(conn,user["id"],"event.update","event",id,S(b,"title_en",200),request.client.host if request.client else ""); return ok({"message":"Event updated."})
    finally: conn.close()

@app.delete("/api/admin/events/{id:int}")
def admin_event_delete(id:int, request: Request):
    conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("DELETE FROM events WHERE id=?",(id,)); conn.commit(); audit(conn,user["id"],"event.delete","event",id,"",request.client.host if request.client else ""); return ok({"message":"Deleted."})
    finally: conn.close()

@app.get("/api/admin/events/{id:int}/registrations")
def admin_event_registrations_list(id:int, request: Request):
    conn=db()
    try:
        user,err=require_admin(request,conn)
        if err: return err
        return ok(rows(conn,"SELECT * FROM event_registrations WHERE event_id=? ORDER BY created_at DESC",(id,)))
    finally: conn.close()

# News
@app.post("/api/admin/news")
async def admin_news_create(request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("""INSERT INTO news(title_en,title_sw,summary_en,summary_sw,body_en,body_sw,category,image_url,status,published_at)
            VALUES(?,?,?,?,?,?,?,?,?,?)""",
            (S(b,"title_en",200),S(b,"title_sw",200),S(b,"summary_en"),S(b,"summary_sw"),S(b,"body_en"),S(b,"body_sw"),S(b,"category",60) or "news",S(b,"image_url",500),S(b,"status",30) or "published",S(b,"published_at",30) or None))
        conn.commit(); audit(conn,user["id"],"news.create","news","",S(b,"title_en",200),request.client.host if request.client else ""); return ok({"message":"News created."})
    finally: conn.close()

@app.put("/api/admin/news/{id:int}")
async def admin_news_update(id:int, request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("""UPDATE news SET title_en=?,title_sw=?,summary_en=?,summary_sw=?,body_en=?,body_sw=?,category=?,image_url=?,status=?,published_at=? WHERE id=?""",
            (S(b,"title_en",200),S(b,"title_sw",200),S(b,"summary_en"),S(b,"summary_sw"),S(b,"body_en"),S(b,"body_sw"),S(b,"category",60) or "news",S(b,"image_url",500),S(b,"status",30) or "published",S(b,"published_at",30) or None,id))
        conn.commit(); audit(conn,user["id"],"news.update","news",id,S(b,"title_en",200),request.client.host if request.client else ""); return ok({"message":"News updated."})
    finally: conn.close()

@app.delete("/api/admin/news/{id:int}")
def admin_news_delete(id:int, request: Request):
    conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("DELETE FROM news WHERE id=?",(id,)); conn.commit(); audit(conn,user["id"],"news.delete","news",id,"",request.client.host if request.client else ""); return ok({"message":"Deleted."})
    finally: conn.close()

# Stories
@app.post("/api/admin/stories")
async def admin_story_create(request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("""INSERT INTO stories(title_en,title_sw,body_en,body_sw,image_url,consent_confirmed,safeguarding_reviewed,status,published_at)
            VALUES(?,?,?,?,?,?,?,?,?)""",
            (S(b,"title_en",200),S(b,"title_sw",200),S(b,"body_en"),S(b,"body_sw"),S(b,"image_url",500),I(b,"consent_confirmed"),I(b,"safeguarding_reviewed"),S(b,"status",30) or "draft",S(b,"published_at",30) or None))
        conn.commit(); audit(conn,user["id"],"story.create","story","",S(b,"title_en",200),request.client.host if request.client else ""); return ok({"message":"Story created."})
    finally: conn.close()

@app.put("/api/admin/stories/{id:int}")
async def admin_story_update(id:int, request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("""UPDATE stories SET title_en=?,title_sw=?,body_en=?,body_sw=?,image_url=?,consent_confirmed=?,safeguarding_reviewed=?,status=?,published_at=? WHERE id=?""",
            (S(b,"title_en",200),S(b,"title_sw",200),S(b,"body_en"),S(b,"body_sw"),S(b,"image_url",500),I(b,"consent_confirmed"),I(b,"safeguarding_reviewed"),S(b,"status",30) or "draft",S(b,"published_at",30) or None,id))
        conn.commit(); audit(conn,user["id"],"story.update","story",id,S(b,"title_en",200),request.client.host if request.client else ""); return ok({"message":"Story updated."})
    finally: conn.close()

@app.delete("/api/admin/stories/{id:int}")
def admin_story_delete(id:int, request: Request):
    conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("DELETE FROM stories WHERE id=?",(id,)); conn.commit(); audit(conn,user["id"],"story.delete","story",id,"",request.client.host if request.client else ""); return ok({"message":"Deleted."})
    finally: conn.close()

# Media
@app.post("/api/admin/media")
async def admin_media_create(request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        kind=S(b,"kind",20) or "photo"
        conn.execute("""INSERT INTO media(kind,title_en,title_sw,caption_en,caption_sw,url,thumbnail_url,category,consent_confirmed,public_visible)
            VALUES(?,?,?,?,?,?,?,?,?,?)""",
            (kind,S(b,"title_en",200),S(b,"title_sw",200),S(b,"caption_en"),S(b,"caption_sw"),S(b,"url",1000),S(b,"thumbnail_url",1000),S(b,"category",60),I(b,"consent_confirmed"),I(b,"public_visible")))
        conn.commit(); audit(conn,user["id"],"media.create","media","",S(b,"title_en",200),request.client.host if request.client else ""); return ok({"message":"Media saved."})
    finally: conn.close()

@app.put("/api/admin/media/{id:int}")
async def admin_media_update(id:int, request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        kind=S(b,"kind",20) or "photo"
        conn.execute("""UPDATE media SET kind=?,title_en=?,title_sw=?,caption_en=?,caption_sw=?,url=?,thumbnail_url=?,category=?,consent_confirmed=?,public_visible=? WHERE id=?""",
            (kind,S(b,"title_en",200),S(b,"title_sw",200),S(b,"caption_en"),S(b,"caption_sw"),S(b,"url",1000),S(b,"thumbnail_url",1000),S(b,"category",60),I(b,"consent_confirmed"),I(b,"public_visible"),id))
        conn.commit(); audit(conn,user["id"],"media.update","media",id,S(b,"title_en",200),request.client.host if request.client else ""); return ok({"message":"Media updated."})
    finally: conn.close()

@app.delete("/api/admin/media/{id:int}")
def admin_media_delete(id:int, request: Request):
    conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("DELETE FROM media WHERE id=?",(id,)); conn.commit(); audit(conn,user["id"],"media.delete","media",id,"",request.client.host if request.client else ""); return ok({"message":"Deleted."})
    finally: conn.close()

# Products
@app.post("/api/admin/products")
async def admin_product_create(request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("""INSERT INTO products(name_en,name_sw,description_en,description_sw,price,currency,image_url,category,availability)
            VALUES(?,?,?,?,?,?,?,?,?)""",
            (S(b,"name_en",200),S(b,"name_sw",200),S(b,"description_en"),S(b,"description_sw"),float(F(b,"price") or 0),S(b,"currency",10) or "TZS",S(b,"image_url",500),S(b,"category",60) or "merchandise",S(b,"availability",30) or "in_stock"))
        conn.commit(); audit(conn,user["id"],"product.create","product","",S(b,"name_en",200),request.client.host if request.client else ""); return ok({"message":"Product created."})
    finally: conn.close()

@app.put("/api/admin/products/{id:int}")
async def admin_product_update(id:int, request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("""UPDATE products SET name_en=?,name_sw=?,description_en=?,description_sw=?,price=?,currency=?,image_url=?,category=?,availability=? WHERE id=?""",
            (S(b,"name_en",200),S(b,"name_sw",200),S(b,"description_en"),S(b,"description_sw"),float(F(b,"price") or 0),S(b,"currency",10) or "TZS",S(b,"image_url",500),S(b,"category",60) or "merchandise",S(b,"availability",30) or "in_stock",id))
        conn.commit(); audit(conn,user["id"],"product.update","product",id,S(b,"name_en",200),request.client.host if request.client else ""); return ok({"message":"Product updated."})
    finally: conn.close()

@app.delete("/api/admin/products/{id:int}")
def admin_product_delete(id:int, request: Request):
    conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("DELETE FROM products WHERE id=?",(id,)); conn.commit(); audit(conn,user["id"],"product.delete","product",id,"",request.client.host if request.client else ""); return ok({"message":"Deleted."})
    finally: conn.close()

# Impact
@app.post("/api/admin/impact")
async def admin_impact_create(request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("""INSERT INTO impact_stats(label_en,label_sw,value,suffix,period,source,verification_status,public_visible,sort_order)
            VALUES(?,?,?,?,?,?,?,?,?)""",
            (S(b,"label_en",200),S(b,"label_sw",200),float(F(b,"value") or 0),S(b,"suffix",30),S(b,"period",60),S(b,"source",200),S(b,"verification_status",30) or "pending",I(b,"public_visible"),I(b,"sort_order")))
        conn.commit(); return ok({"message":"Impact stat saved."})
    finally: conn.close()
@app.put("/api/admin/impact/{id:int}")
async def admin_impact_update(id:int, request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("""UPDATE impact_stats SET label_en=?,label_sw=?,value=?,suffix=?,period=?,source=?,verification_status=?,public_visible=?,sort_order=?,updated_at=datetime('now') WHERE id=?""",
            (S(b,"label_en",200),S(b,"label_sw",200),float(F(b,"value") or 0),S(b,"suffix",30),S(b,"period",60),S(b,"source",200),S(b,"verification_status",30) or "pending",I(b,"public_visible"),I(b,"sort_order"),id))
        conn.commit(); return ok({"message":"Impact stat updated."})
    finally: conn.close()
@app.delete("/api/admin/impact/{id:int}")
def admin_impact_delete(id:int, request: Request):
    conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("DELETE FROM impact_stats WHERE id=?",(id,)); conn.commit(); return ok({"message":"Deleted."})
    finally: conn.close()

# Leadership
@app.post("/api/admin/leadership")
async def admin_leadership_create(request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("""INSERT INTO leadership(full_name,position_en,position_sw,bio_en,bio_sw,responsibilities_en,responsibilities_sw,image_url,sort_order,public_visible)
            VALUES(?,?,?,?,?,?,?,?,?,?)""",
            (S(b,"full_name",160),S(b,"position_en",160),S(b,"position_sw",160),S(b,"bio_en"),S(b,"bio_sw"),S(b,"responsibilities_en"),S(b,"responsibilities_sw"),S(b,"image_url",500),I(b,"sort_order"),I(b,"public_visible")))
        conn.commit(); return ok({"message":"Leader saved."})
    finally: conn.close()
@app.put("/api/admin/leadership/{id:int}")
async def admin_leadership_update(id:int, request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("""UPDATE leadership SET full_name=?,position_en=?,position_sw=?,bio_en=?,bio_sw=?,responsibilities_en=?,responsibilities_sw=?,image_url=?,sort_order=?,public_visible=? WHERE id=?""",
            (S(b,"full_name",160),S(b,"position_en",160),S(b,"position_sw",160),S(b,"bio_en"),S(b,"bio_sw"),S(b,"responsibilities_en"),S(b,"responsibilities_sw"),S(b,"image_url",500),I(b,"sort_order"),I(b,"public_visible"),id))
        conn.commit(); return ok({"message":"Leader updated."})
    finally: conn.close()
@app.delete("/api/admin/leadership/{id:int}")
def admin_leadership_delete(id:int, request: Request):
    conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("DELETE FROM leadership WHERE id=?",(id,)); conn.commit(); return ok({"message":"Deleted."})
    finally: conn.close()

# Reports
@app.post("/api/admin/reports")
async def admin_report_create(request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("""INSERT INTO reports(title_en,title_sw,category,period,file_url,summary_en,summary_sw,public_visible,published_at)
            VALUES(?,?,?,?,?,?,?,?,?)""",
            (S(b,"title_en",200),S(b,"title_sw",200),S(b,"category",60) or "general",S(b,"period",60),S(b,"file_url",1000),S(b,"summary_en"),S(b,"summary_sw"),I(b,"public_visible"),S(b,"published_at",30) or None))
        conn.commit(); return ok({"message":"Report saved."})
    finally: conn.close()
@app.put("/api/admin/reports/{id:int}")
async def admin_report_update(id:int, request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("""UPDATE reports SET title_en=?,title_sw=?,category=?,period=?,file_url=?,summary_en=?,summary_sw=?,public_visible=?,published_at=? WHERE id=?""",
            (S(b,"title_en",200),S(b,"title_sw",200),S(b,"category",60) or "general",S(b,"period",60),S(b,"file_url",1000),S(b,"summary_en"),S(b,"summary_sw"),I(b,"public_visible"),S(b,"published_at",30) or None,id))
        conn.commit(); return ok({"message":"Report updated."})
    finally: conn.close()
@app.delete("/api/admin/reports/{id:int}")
def admin_report_delete(id:int, request: Request):
    conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        conn.execute("DELETE FROM reports WHERE id=?",(id,)); conn.commit(); return ok({"message":"Deleted."})
    finally: conn.close()

# Status endpoints
@app.post("/api/admin/donations/{id:int}/status")
async def admin_donation_status(id:int, request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        st=S(b,"status",30)
        conn.execute("UPDATE donations SET status=?, verified_by=?, verified_at=datetime('now') WHERE id=?",(st, user["id"], id)); conn.commit()
        audit(conn,user["id"],"donation.status","donation",id,st,request.client.host if request.client else ""); return ok({"message":"Donation updated."})
    finally: conn.close()

@app.post("/api/admin/volunteers/{id:int}/status")
async def admin_volunteer_status(id:int, request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        st=S(b,"status",30)
        if "admin_note" in b:
            note=S(b,"admin_note",1000)
            conn.execute("UPDATE volunteers SET status=?, admin_note=? WHERE id=?",(st,note,id))
        else:
            conn.execute("UPDATE volunteers SET status=? WHERE id=?",(st,id))
        conn.commit(); audit(conn,user["id"],"volunteer.status","volunteer",id,st,request.client.host if request.client else ""); return ok({"message":"Volunteer updated."})
    finally: conn.close()

@app.post("/api/admin/partnerships/{id:int}/status")
async def admin_partnership_status(id:int, request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        st=S(b,"status",30)
        if "admin_note" in b:
            note=S(b,"admin_note",1000)
            conn.execute("UPDATE partnerships SET status=?, admin_note=? WHERE id=?",(st,note,id))
        else:
            conn.execute("UPDATE partnerships SET status=? WHERE id=?",(st,id))
        conn.commit(); audit(conn,user["id"],"partnership.status","partnership",id,st,request.client.host if request.client else ""); return ok({"message":"Partnership updated."})
    finally: conn.close()

@app.post("/api/admin/contacts/{id:int}/status")
async def admin_contact_status(id:int, request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        st=S(b,"status",30)
        conn.execute("UPDATE contact_messages SET status=? WHERE id=?",(st,id)); conn.commit(); return ok({"message":"Message updated."})
    finally: conn.close()

@app.post("/api/admin/orders/{id:int}/status")
async def admin_order_status(id:int, request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        st=S(b,"status",30)
        conn.execute("UPDATE orders SET status=? WHERE id=?",(st,id)); conn.commit(); audit(conn,user["id"],"order.status","order",id,st,request.client.host if request.client else ""); return ok({"message":"Order updated."})
    finally: conn.close()

# Users
@app.post("/api/admin/users")
async def admin_user_create(request: Request):
    b=await body(request); conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        if user["role"] != "founder":
            return bad("Only founder can create users.", 403)
        name=S(b,"name",120); email=S(b,"email",120).lower(); password=str(b.get("password") or ""); role=S(b,"role",30).lower() or "chairperson"
        if role not in ("founder","chairperson"): role="chairperson"
        if len(name)<2 or not is_email(email) or len(password)<10:
            return bad("Name, valid email, and password (min 10 chars) are required.")
        exists = one(conn,"SELECT id FROM users WHERE email=?",(email,))
        if exists: return bad("Email already exists.", 409)
        conn.execute("INSERT INTO users(name,email,password_hash,role) VALUES(?,?,?,?)",(name,email,hash_password(password),role))
        conn.commit(); audit(conn,user["id"],"user.create","user","",email,request.client.host if request.client else ""); return ok({"message":"User created."})
    finally: conn.close()

@app.post("/api/admin/users/{id:int}/toggle")
def admin_user_toggle(id:int, request: Request):
    conn=db()
    try:
        user,err=_require_post(request,conn)
        if err: return err
        if user["role"] != "founder": return bad("Only founder can manage users.", 403)
        if int(user["id"]) == int(id): return bad("You cannot disable your own account.", 400)
        target = one(conn,"SELECT id,is_active FROM users WHERE id=?",(id,))
        if not target: return bad("User not found.", 404)
        newv = 0 if int(target["is_active"]) else 1
        conn.execute("UPDATE users SET is_active=?, updated_at=datetime('now') WHERE id=?",(newv,id)); conn.commit()
        audit(conn,user["id"],"user.toggle","user",id,("enabled" if newv else "disabled"),request.client.host if request.client else "")
        return ok({"message":"User updated."})
    finally: conn.close()
