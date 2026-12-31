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

## Collaborator access (GitHub)

The repository is public, so every collaborator can see all code and changes on `main`. To give a GitHub collaborator access to the **admin portal**, use either of these paths:

**Path A — Founder-created admin account (works immediately, no extra setup):**
1. The founder signs in at `/admin` and opens **Administration → Users**.
2. Create a user with the `chairperson` role using the collaborator's name and email, and share the temporary password securely.
3. The collaborator signs in at `/admin` with email and password. `chairperson` can manage all content and review submissions; only `founder` can create/disable admin users.

**Path B — Sign in with GitHub (optional, for live GitHub collaborators):**
1. In the GitHub organization/account that owns `Absober/caring-heart-vision-foundation`, create a **GitHub OAuth App**:
   - Homepage URL: your deployed site URL (e.g. `http://127.0.0.1:3000` locally)
   - Authorization callback URL: `http://127.0.0.1:3000/api/auth/github/callback` (or your deployed origin + `/api/auth/github/callback`; set `CHVF_OAUTH_REDIRECT_URI` if the callback is served by a different origin)
   - Do **not** grant organization SSO unless all intended collaborators are approved.
2. Set the backend environment variables (never commit them):
   - `GITHUB_CLIENT_ID`, `GITHUB_CLIENT_SECRET`
   - `CHVF_PUBLIC_ORIGIN` (your public site origin, e.g. `https://your-domain`)
   - `CHVF_OAUTH_REDIRECT_URI` (optional exact callback URL registered in the OAuth App)
   - `GITHUB_ADMIN_REPO` (default `Absober/caring-heart-vision-foundation`)
   - `CHVF_ADMIN_GITHUB_USERS` (optional comma-separated allowlist of GitHub logins; leave unset to allow all collaborators of `GITHUB_ADMIN_REPO`)
3. Restart the backend. The **Sign in with GitHub** button appears on `/admin` only when OAuth is configured.
4. On sign-in, the backend verifies the account is an actual collaborator of `GITHUB_ADMIN_REPO` via GitHub's API (204 response), creates or links a local `chairperson` user, starts an HttpOnly session with CSRF protection, and records the login in the audit log. Disabled accounts and non-collaborators are denied.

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
- `GITHUB_CLIENT_ID`, `GITHUB_CLIENT_SECRET` - optional GitHub OAuth App credentials for collaborator admin sign-in
- `GITHUB_ADMIN_REPO` - repository whose collaborators may sign in (default `Absober/caring-heart-vision-foundation`)
- `CHVF_PUBLIC_ORIGIN`, `CHVF_OAUTH_REDIRECT_URI`, `CHVF_ADMIN_GITHUB_USERS` - optional OAuth origin, callback URL override, and login allowlist

## Safety / integrity
- No fabricated beneficiaries, donations, impact numbers, or leadership names are shown publicly by default.
- Donations are recorded as pledges/inquiries/evidence and **manually verified** by admins (no automatic mobile-money verification).
- Volunteer/partnership forms require contact consent.
- Stories require consent + safeguarding review before publication.
- Inputs validated server-side; passwords hashed with PBKDF2-SHA256; session cookie HttpOnly; CSRF token required for admin mutations.

## Donation / order reference
- Donation number (public): **351954500** (name: Caring Heart Vision) — manual confirmation.
- T-shirt: **TSh 15,000**. Juice: **TSh 1,500**.
