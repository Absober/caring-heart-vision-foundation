 # Caring Heart Vision Foundation – Website & Admin System

**Motto:** From Our Heart to Their Hands.  
**Location:** Mbeya, Tanzania  
**Established:** 26 December 2025

A production-oriented humanitarian website and administration system for Caring Heart Vision Foundation. It includes a public bilingual (English/Kiswahili) website, donation/volunteer/partnership/order forms, and a secure admin dashboard backed by a real SQLite database.

## What is included

### Public website
- Home page (hero, mission intro, programs, impact stats, projects, events, news/stories, donation CTA, newsletter)
- About page (story, vision, mission, values, objectives, areas of intervention)
- Programs (6 core programs, detail view)
- Projects & activities (filter by status/category)
- Impact & transparency (verified public stats + reports list)
- Leadership/team page (published profiles from admin)
- Events & campaigns (listing + registration)
- News & stories (stories require consent + safeguarding review flags before publication)
- Support shop (T-shirt & Juice) with order/inquiry submission
- Donation page (pledge/inquiry/payment evidence submission + manual verification workflow)
- Get involved (volunteer & partnership forms)
- Contact page (configurable contacts + map + social links)
- Bilingual EN/SW toggle (persists, no page-context loss)
- Privacy Policy, Terms, Child Safeguarding modal

### Admin portal (`/admin.html`)
- Secure cookie session auth + CSRF protection on admin mutations
- Initial setup (first admin creation) when no users exist
- Roles: `founder` and `chairperson` (founder can create/disable users)
- Dashboard stats from real DB records
- Manage: Programs, Projects, Events, News, Stories, Media, Impact stats, Leadership, Products, Orders, Reports, Settings
- Review/update: Donations (pledge/inquiry/evidence → reviewed/verified/approved), Volunteers, Partnerships, Contact messages, Orders
- Newsletter subscribers list
- Audit log of admin actions
- Website settings (contacts, donation details, social links, map embed)

## Tech stack (runnable in this environment)
- **Backend:** ASP.NET Core (.NET 9) minimal API
- **Database:** SQLite (parameterized SQL, WAL, foreign keys enabled)
- **Frontend:** Responsive HTML/CSS/vanilla JS (served by the API)
- **Auth:** PBKDF2 password hashing, HttpOnly cookie sessions, CSRF token

> The master spec preferred Next.js/TypeScript/Postgres. This environment has .NET 9 installed but not Node.js. The implementation uses .NET for a fully runnable, functional system now; the schema and API are structured to be portable to PostgreSQL/Prisma/Next.js in a future iteration.

## Run locally

Prerequisite: .NET 9 SDK.

```powershell
cd "caring-heart-foundation/src/Chvf.Api"
dotnet run
```

Then open:
- Public site: `http://127.0.0.1:5000` (or the URL shown in console)
- Admin portal: `http://127.0.0.1:5000/admin.html`

On first run, create the initial administrator account on the admin page (Setup screen appears automatically when no users exist). Use a strong password (10+ chars).

## Configuration (environment variables)
- `CHVF_DB_PATH` – path to SQLite DB file (default: `src/Chvf.Api/data/chvf.db` next to app base)
- `ASPNETCORE_URLS` / `ASPNETCORE_ENVIRONMENT` – standard ASP.NET hosting settings

## Data & security notes
- Donation submissions are recorded as **pledges/inquiries/evidence** and are **not** auto-verified. An admin must review and mark verified/approved.
- Impact stats are only shown publicly when `public_visible=1` and verification status is `verified` or `approved`.
- Stories are only shown publicly when `consent_confirmed=1` and `safeguarding_reviewed=1`.
- Do not publish children's private/sensitive information. Obtain documented consent before publishing beneficiary media.
- No real payment gateway is integrated; mobile money details are configurable and displayed as manual instructions.
- Passwords are hashed with PBKDF2 (SHA-256). Sessions expire after 8 hours.
- Change admin passwords and set real contact/payment details before production use.

## Project structure
```
caring-heart-foundation/
  README.md
  src/Chvf.Api/
    Chvf.Api.csproj
    Program.cs            # API endpoints, auth, admin CRUD
    Infrastructure/
      Db.cs               # SQLite schema + seed
      Security.cs         # hashing, tokens, validation
    wwwroot/
      index.html          # public site (all pages/sections)
      admin.html          # admin portal
      css/styles.css      # design system
      js/app.js           # public site logic (routing, i18n, forms, rendering)
      js/admin.js         # admin dashboard logic
```

## Backup / recovery
- The SQLite database is a single file (`CHVF_DB_PATH`). Back it up by copying the file while the app is stopped (or use SQLite backup). Keep backups secure (contains personal submission data).
- For production, move to managed PostgreSQL and enable automated backups.

## Continuous integration
GitHub Actions restores and builds the API on pushes and pull requests. The project does not yet include an automated test suite; the build workflow checks compilation only.

## Default seeded content
- 6 core programs, 2 store products (T-shirt 15,000 TZS, Juice 1,500 TZS), and 4 verified sample impact placeholders (foundation facts) are seeded on first run. Replace/update all content via the admin dashboard.

## Admin manual (quick)
1. Go to `/admin.html` and sign in.
2. **Settings:** set real phone, email, WhatsApp, social links, map embed, donation number/name.
3. **Programs/Projects/Events/News:** create and publish content (EN + SW fields).
4. **Impact Stats:** add stats with source + period; mark verified/approved and public-visible to show on site.
5. **Stories:** only publish when consent and safeguarding are confirmed.
6. **Donations/Volunteers/Partnerships/Orders:** review submissions and update status.
7. **Users:** Founder can create the Chairperson admin account.

## Known limitations / next steps
- No real SMS/email/payment gateway integrations (placeholders/config only; wire with verified providers).
- File uploads are URL-based in this version; add authenticated file upload + object storage for production.
- Postgres/Prisma migration recommended for multi-user production scale.
- Add automated tests and review production security, privacy, and safeguarding requirements before deployment.
