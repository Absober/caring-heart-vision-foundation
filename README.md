# Caring Heart Vision Foundation - Website & Admin System

**Motto:** From Our Heart to Their Hands.  
**Location:** Mbeya, Tanzania  
**Established:** 26 December 2025

A production-oriented humanitarian website and administration system for Caring Heart Vision Foundation. It includes a public bilingual (English/Kiswahili) website, donation/volunteer/partnership/order forms, and a secure admin dashboard backed by a real SQLite database.

## Tech stack (current)

- **Frontend:** Next.js (React, TypeScript) — `frontend/`
- **Backend API:** FastAPI (Python) + SQLite — `backend/`
- **Database:** SQLite (WAL mode), auto-created and seeded on first run

> Note: This project was migrated from the previous C#/ASP.NET implementation to Next.js + FastAPI.

## What is included

### Public website
- Home, About, Programs (6), Projects & activities, Impact & transparency, Leadership, Events & campaigns, News & stories, Support shop (T-shirt & Juice), Donation page, Get involved (volunteer & partnership), Contact
- English/Kiswahili language toggle
- Mobile-responsive, red/white humane design
- Working forms: contact, newsletter, donation pledge/inquiry/evidence, volunteer, partnership, event registration, shop order

### Admin dashboard (`/admin`)
- Secure login (session cookie + CSRF)
- First-run setup (no hardcoded credentials)
- Roles: `founder` (full access, can create/disable users) and `chairperson`
- Dashboard stats, full CRUD for programs/projects/events/news/stories/media/products/impact/leadership/reports/settings
- Review workflows for donations, volunteers, partnerships, orders, contact messages
- Audit log

## Run locally

### 1) Backend (FastAPI)
```bash
cd backend
python -m venv .venv
# Windows: .venv\Scripts\activate
# macOS/Linux: source .venv/bin/activate
pip install -r requirements.txt
uvicorn app.main:app --reload --host 127.0.0.1 --port 8000
```

API health: `http://127.0.0.1:8000/api/health`

### 2) Frontend (Next.js)
```bash
cd frontend
npm install
npm run dev
```

- Website: `http://127.0.0.1:3000/`
- Admin: `http://127.0.0.1:3000/admin`

The Next.js dev server proxies `/api/*` to `http://127.0.0.1:8000` by default (configure with `BACKEND_URL`).

## Admin setup (first run)
1. Open `/admin`.
2. When no admin user exists, the **Initial Setup** form is shown.
3. Create the first founder account (strong password, min 10 chars).
4. Sign in.

## Forgot admin password / recover access
Do **not** delete the SQLite database - that would erase real site data. Use one of these safe options:

1. **Forgot password on `/admin`** (recommended): click **Forgot password?**, enter the administrator email, and you will receive a single-use code valid for 30 minutes. Enter the code together with a new password (minimum 10 characters), then sign in.
   - With SMTP configured, the code is emailed.
   - When running locally without SMTP, the code is displayed on screen **only for loopback requests** (`127.0.0.1` / `localhost`). Set `CHVF_DISABLE_LOCAL_RESET=1` to disable on-screen codes on a public deployment.
   - Requests are rate-limited, reset codes are stored as SHA-256 hashes and expire after one use, and all active admin sessions are signed out on reset.
2. **Offline local recovery tool** (requires access to the server's database file):
   ```bash
   cd backend
   python reset_admin_password.py --email nehemia@gmail.com
   # you will be prompted securely for the new password
   ```

## Configuration
- `CHVF_DB_PATH` - optional SQLite database path (default: `backend/data/chvf.db`)
- `BACKEND_URL` - frontend proxy target for `/api` (default: `http://127.0.0.1:8000`)
- `SMTP_HOST`, `SMTP_PORT` (default 587), `SMTP_USER`, `SMTP_PASS`, `SMTP_FROM`, `SMTP_TLS`, `SMTP_SSL` - optional SMTP settings for emailing admin password reset codes
- `CHVF_DISABLE_LOCAL_RESET=1` - disable showing reset codes on screen for local requests

## Safety / integrity
- No fabricated beneficiaries, donations, impact numbers, or leadership names are shown publicly by default.
- Donations are recorded as pledges/inquiries/evidence and **manually verified** by admins (no automatic mobile-money verification).
- Volunteer/partnership forms require contact consent.
- Stories require consent + safeguarding review before publication.
- Inputs validated server-side; passwords hashed with PBKDF2-SHA256; session cookie HttpOnly; CSRF token required for admin mutations.

## Donation / order reference
- Donation number (public): **351954500** (name: Caring Heart Vision) — manual confirmation.
- T-shirt: **TSh 15,000**. Juice: **TSh 1,500**.
