import os
import sqlite3
from pathlib import Path

SCHEMA_SQL = r"""
        CREATE TABLE IF NOT EXISTS users (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            name TEXT NOT NULL,
            email TEXT NOT NULL UNIQUE,
            password_hash TEXT NOT NULL,
            role TEXT NOT NULL CHECK(role IN ('founder','chairperson')),
            github_login TEXT,
            is_active INTEGER NOT NULL DEFAULT 1,
            created_at TEXT NOT NULL DEFAULT (datetime('now')),
            updated_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS sessions (
            id TEXT PRIMARY KEY,
            user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE,
            csrf_token TEXT NOT NULL,
            created_at TEXT NOT NULL DEFAULT (datetime('now')),
            expires_at TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS password_reset_tokens (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE,
            token_hash TEXT NOT NULL UNIQUE,
            expires_at TEXT NOT NULL,
            used_at TEXT,
            created_at TEXT NOT NULL DEFAULT (datetime('now')),
            ip TEXT NOT NULL DEFAULT ''
        );
        CREATE TABLE IF NOT EXISTS site_settings (
            key TEXT PRIMARY KEY,
            value TEXT NOT NULL,
            updated_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS pages (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            slug TEXT NOT NULL UNIQUE,
            title_en TEXT NOT NULL,
            title_sw TEXT NOT NULL DEFAULT '',
            body_en TEXT NOT NULL DEFAULT '',
            body_sw TEXT NOT NULL DEFAULT '',
            meta_desc_en TEXT NOT NULL DEFAULT '',
            meta_desc_sw TEXT NOT NULL DEFAULT '',
            updated_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS programs (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            slug TEXT NOT NULL UNIQUE,
            title_en TEXT NOT NULL,
            title_sw TEXT NOT NULL DEFAULT '',
            summary_en TEXT NOT NULL DEFAULT '',
            summary_sw TEXT NOT NULL DEFAULT '',
            description_en TEXT NOT NULL DEFAULT '',
            description_sw TEXT NOT NULL DEFAULT '',
            objectives_en TEXT NOT NULL DEFAULT '',
            objectives_sw TEXT NOT NULL DEFAULT '',
            target_en TEXT NOT NULL DEFAULT '',
            target_sw TEXT NOT NULL DEFAULT '',
            activities_en TEXT NOT NULL DEFAULT '',
            activities_sw TEXT NOT NULL DEFAULT '',
            image_url TEXT NOT NULL DEFAULT '',
            status TEXT NOT NULL DEFAULT 'published' CHECK(status IN ('draft','published','archived')),
            sort_order INTEGER NOT NULL DEFAULT 0,
            created_at TEXT NOT NULL DEFAULT (datetime('now')),
            updated_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS projects (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            title_en TEXT NOT NULL,
            title_sw TEXT NOT NULL DEFAULT '',
            summary_en TEXT NOT NULL DEFAULT '',
            summary_sw TEXT NOT NULL DEFAULT '',
            description_en TEXT NOT NULL DEFAULT '',
            description_sw TEXT NOT NULL DEFAULT '',
            category TEXT NOT NULL DEFAULT 'general',
            status TEXT NOT NULL DEFAULT 'planned' CHECK(status IN ('planned','ongoing','completed')),
            location TEXT NOT NULL DEFAULT 'Mbeya, Tanzania',
            start_date TEXT,
            end_date TEXT,
            budget_amount REAL,
            budget_currency TEXT NOT NULL DEFAULT 'TZS',
            budget_public INTEGER NOT NULL DEFAULT 0,
            outcomes_en TEXT NOT NULL DEFAULT '',
            outcomes_sw TEXT NOT NULL DEFAULT '',
            image_url TEXT NOT NULL DEFAULT '',
            report_url TEXT NOT NULL DEFAULT '',
            created_at TEXT NOT NULL DEFAULT (datetime('now')),
            updated_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS activities (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            project_id INTEGER REFERENCES projects(id) ON DELETE SET NULL,
            title_en TEXT NOT NULL,
            title_sw TEXT NOT NULL DEFAULT '',
            description_en TEXT NOT NULL DEFAULT '',
            description_sw TEXT NOT NULL DEFAULT '',
            activity_date TEXT,
            location TEXT NOT NULL DEFAULT '',
            image_url TEXT NOT NULL DEFAULT '',
            created_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS donations (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            reference TEXT NOT NULL UNIQUE,
            kind TEXT NOT NULL DEFAULT 'pledge' CHECK(kind IN ('pledge','inquiry','evidence','verified','approved')),
            donor_name TEXT NOT NULL,
            donor_email TEXT NOT NULL DEFAULT '',
            donor_phone TEXT NOT NULL DEFAULT '',
            amount REAL,
            currency TEXT NOT NULL DEFAULT 'TZS',
            method TEXT NOT NULL DEFAULT 'mobile_money',
            campaign TEXT NOT NULL DEFAULT '',
            message TEXT NOT NULL DEFAULT '',
            evidence_note TEXT NOT NULL DEFAULT '',
            status TEXT NOT NULL DEFAULT 'submitted' CHECK(status IN ('submitted','reviewed','verified','approved','rejected')),
            verified_by INTEGER REFERENCES users(id),
            verified_at TEXT,
            created_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS donation_campaigns (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            title_en TEXT NOT NULL,
            title_sw TEXT NOT NULL DEFAULT '',
            description_en TEXT NOT NULL DEFAULT '',
            description_sw TEXT NOT NULL DEFAULT '',
            goal_amount REAL,
            raised_amount REAL NOT NULL DEFAULT 0,
            currency TEXT NOT NULL DEFAULT 'TZS',
            status TEXT NOT NULL DEFAULT 'active' CHECK(status IN ('draft','active','closed')),
            start_date TEXT,
            end_date TEXT,
            image_url TEXT NOT NULL DEFAULT '',
            created_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS volunteers (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            full_name TEXT NOT NULL,
            email TEXT NOT NULL DEFAULT '',
            phone TEXT NOT NULL DEFAULT '',
            location TEXT NOT NULL DEFAULT '',
            interests TEXT NOT NULL DEFAULT '',
            skills TEXT NOT NULL DEFAULT '',
            availability TEXT NOT NULL DEFAULT '',
            motivation TEXT NOT NULL DEFAULT '',
            consent INTEGER NOT NULL DEFAULT 0,
            status TEXT NOT NULL DEFAULT 'pending' CHECK(status IN ('pending','reviewed','approved','declined')),
            admin_note TEXT NOT NULL DEFAULT '',
            created_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS partnerships (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            organization_name TEXT NOT NULL,
            contact_person TEXT NOT NULL DEFAULT '',
            email TEXT NOT NULL DEFAULT '',
            phone TEXT NOT NULL DEFAULT '',
            partnership_type TEXT NOT NULL DEFAULT '',
            message TEXT NOT NULL DEFAULT '',
            consent INTEGER NOT NULL DEFAULT 0,
            status TEXT NOT NULL DEFAULT 'pending' CHECK(status IN ('pending','reviewed','approved','declined')),
            admin_note TEXT NOT NULL DEFAULT '',
            created_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS sponsorships (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            name TEXT NOT NULL,
            email TEXT NOT NULL DEFAULT '',
            phone TEXT NOT NULL DEFAULT '',
            interest TEXT NOT NULL DEFAULT '',
            message TEXT NOT NULL DEFAULT '',
            status TEXT NOT NULL DEFAULT 'pending',
            created_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS events (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            title_en TEXT NOT NULL,
            title_sw TEXT NOT NULL DEFAULT '',
            description_en TEXT NOT NULL DEFAULT '',
            description_sw TEXT NOT NULL DEFAULT '',
            category TEXT NOT NULL DEFAULT 'event',
            location TEXT NOT NULL DEFAULT 'Mbeya, Tanzania',
            event_date TEXT,
            end_date TEXT,
            capacity INTEGER,
            status TEXT NOT NULL DEFAULT 'upcoming' CHECK(status IN ('draft','upcoming','ongoing','completed','cancelled')),
            image_url TEXT NOT NULL DEFAULT '',
            created_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS event_registrations (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            event_id INTEGER NOT NULL REFERENCES events(id) ON DELETE CASCADE,
            full_name TEXT NOT NULL,
            email TEXT NOT NULL DEFAULT '',
            phone TEXT NOT NULL DEFAULT '',
            note TEXT NOT NULL DEFAULT '',
            created_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS impact_stats (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            label_en TEXT NOT NULL,
            label_sw TEXT NOT NULL DEFAULT '',
            value REAL NOT NULL DEFAULT 0,
            suffix TEXT NOT NULL DEFAULT '',
            period TEXT NOT NULL DEFAULT '',
            source TEXT NOT NULL DEFAULT '',
            verification_status TEXT NOT NULL DEFAULT 'pending' CHECK(verification_status IN ('pending','verified','approved')),
            public_visible INTEGER NOT NULL DEFAULT 0,
            sort_order INTEGER NOT NULL DEFAULT 0,
            updated_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS leadership (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            full_name TEXT NOT NULL,
            position_en TEXT NOT NULL,
            position_sw TEXT NOT NULL DEFAULT '',
            bio_en TEXT NOT NULL DEFAULT '',
            bio_sw TEXT NOT NULL DEFAULT '',
            responsibilities_en TEXT NOT NULL DEFAULT '',
            responsibilities_sw TEXT NOT NULL DEFAULT '',
            image_url TEXT NOT NULL DEFAULT '',
            sort_order INTEGER NOT NULL DEFAULT 0,
            public_visible INTEGER NOT NULL DEFAULT 1,
            created_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS news (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            title_en TEXT NOT NULL,
            title_sw TEXT NOT NULL DEFAULT '',
            summary_en TEXT NOT NULL DEFAULT '',
            summary_sw TEXT NOT NULL DEFAULT '',
            body_en TEXT NOT NULL DEFAULT '',
            body_sw TEXT NOT NULL DEFAULT '',
            category TEXT NOT NULL DEFAULT 'news',
            image_url TEXT NOT NULL DEFAULT '',
            status TEXT NOT NULL DEFAULT 'published' CHECK(status IN ('draft','published','archived')),
            published_at TEXT,
            created_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS stories (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            title_en TEXT NOT NULL,
            title_sw TEXT NOT NULL DEFAULT '',
            body_en TEXT NOT NULL DEFAULT '',
            body_sw TEXT NOT NULL DEFAULT '',
            image_url TEXT NOT NULL DEFAULT '',
            consent_confirmed INTEGER NOT NULL DEFAULT 0,
            safeguarding_reviewed INTEGER NOT NULL DEFAULT 0,
            status TEXT NOT NULL DEFAULT 'draft' CHECK(status IN ('draft','published','archived')),
            published_at TEXT,
            created_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS media (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            kind TEXT NOT NULL DEFAULT 'photo' CHECK(kind IN ('photo','video','document')),
            title_en TEXT NOT NULL,
            title_sw TEXT NOT NULL DEFAULT '',
            caption_en TEXT NOT NULL DEFAULT '',
            caption_sw TEXT NOT NULL DEFAULT '',
            url TEXT NOT NULL,
            thumbnail_url TEXT NOT NULL DEFAULT '',
            category TEXT NOT NULL DEFAULT 'general',
            consent_confirmed INTEGER NOT NULL DEFAULT 0,
            public_visible INTEGER NOT NULL DEFAULT 1,
            created_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS products (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            name_en TEXT NOT NULL,
            name_sw TEXT NOT NULL DEFAULT '',
            description_en TEXT NOT NULL DEFAULT '',
            description_sw TEXT NOT NULL DEFAULT '',
            price REAL NOT NULL,
            currency TEXT NOT NULL DEFAULT 'TZS',
            image_url TEXT NOT NULL DEFAULT '',
            category TEXT NOT NULL DEFAULT 'merchandise',
            availability TEXT NOT NULL DEFAULT 'in_stock' CHECK(availability IN ('in_stock','out_of_stock','hidden')),
            created_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS orders (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            reference TEXT NOT NULL UNIQUE,
            customer_name TEXT NOT NULL,
            customer_email TEXT NOT NULL DEFAULT '',
            customer_phone TEXT NOT NULL DEFAULT '',
            customer_location TEXT NOT NULL DEFAULT '',
            note TEXT NOT NULL DEFAULT '',
            total_amount REAL NOT NULL DEFAULT 0,
            currency TEXT NOT NULL DEFAULT 'TZS',
            status TEXT NOT NULL DEFAULT 'pending' CHECK(status IN ('pending','confirmed','fulfilled','cancelled')),
            created_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS order_items (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            order_id INTEGER NOT NULL REFERENCES orders(id) ON DELETE CASCADE,
            product_id INTEGER REFERENCES products(id) ON DELETE SET NULL,
            product_name TEXT NOT NULL,
            quantity INTEGER NOT NULL,
            unit_price REAL NOT NULL,
            line_total REAL NOT NULL
        );
        CREATE TABLE IF NOT EXISTS contact_messages (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            full_name TEXT NOT NULL,
            email TEXT NOT NULL DEFAULT '',
            phone TEXT NOT NULL DEFAULT '',
            subject TEXT NOT NULL DEFAULT '',
            message TEXT NOT NULL,
            status TEXT NOT NULL DEFAULT 'new' CHECK(status IN ('new','read','replied','archived')),
            created_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS newsletter_subscribers (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            email TEXT NOT NULL UNIQUE,
            name TEXT NOT NULL DEFAULT '',
            status TEXT NOT NULL DEFAULT 'active',
            created_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS reports (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            title_en TEXT NOT NULL,
            title_sw TEXT NOT NULL DEFAULT '',
            category TEXT NOT NULL DEFAULT 'general',
            period TEXT NOT NULL DEFAULT '',
            file_url TEXT NOT NULL DEFAULT '',
            summary_en TEXT NOT NULL DEFAULT '',
            summary_sw TEXT NOT NULL DEFAULT '',
            public_visible INTEGER NOT NULL DEFAULT 0,
            published_at TEXT,
            created_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE TABLE IF NOT EXISTS audit_logs (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            user_id INTEGER REFERENCES users(id) ON DELETE SET NULL,
            action TEXT NOT NULL,
            entity_type TEXT NOT NULL DEFAULT '',
            entity_id TEXT NOT NULL DEFAULT '',
            details TEXT NOT NULL DEFAULT '',
            ip_address TEXT NOT NULL DEFAULT '',
            created_at TEXT NOT NULL DEFAULT (datetime('now'))
        );
        CREATE INDEX IF NOT EXISTS idx_sessions_user ON sessions(user_id);
        CREATE INDEX IF NOT EXISTS idx_projects_status ON projects(status);
        CREATE INDEX IF NOT EXISTS idx_donations_status ON donations(status);
        CREATE INDEX IF NOT EXISTS idx_news_status ON news(status);
        CREATE INDEX IF NOT EXISTS idx_events_status ON events(status);
"""


def resolve_db_path() -> Path:
    env = os.environ.get("CHVF_DB_PATH")
    if env:
        return Path(env).resolve()
    return Path(__file__).resolve().parent.parent / "data" / "chvf.db"


def connect(db_path: Path) -> sqlite3.Connection:
    db_path.parent.mkdir(parents=True, exist_ok=True)
    conn = sqlite3.connect(str(db_path), check_same_thread=False)
    conn.row_factory = sqlite3.Row
    conn.execute("PRAGMA journal_mode=WAL;")
    conn.execute("PRAGMA foreign_keys=ON;")
    conn.execute("PRAGMA busy_timeout=5000;")
    return conn


def init_db(conn: sqlite3.Connection) -> None:
    conn.executescript(SCHEMA_SQL)
    cols = {r[1] for r in conn.execute("PRAGMA table_info(users)").fetchall()}
    if "github_login" not in cols:
        conn.execute("ALTER TABLE users ADD COLUMN github_login TEXT")
    conn.execute("CREATE UNIQUE INDEX IF NOT EXISTS idx_users_github_login ON users(github_login) WHERE github_login IS NOT NULL")
    conn.commit()


def _count(conn: sqlite3.Connection, table: str) -> int:
    return int(conn.execute(f"SELECT COUNT(*) FROM {table}").fetchone()[0])


def _set_setting_if_missing(conn: sqlite3.Connection, key: str, value: str) -> None:
    conn.execute("INSERT OR IGNORE INTO site_settings(key,value) VALUES(?,?)", (key, value))


def seed_db(conn: sqlite3.Connection) -> None:
    for k, v in [
        ("org_name", "Caring Heart Vision Foundation"),
        ("motto", "From Our Heart to Their Hands."),
        ("location", "Mbeya, Tanzania"),
        ("phone", "+255 000 000 000"),
        ("email", "info@caringheartvision.org"),
        ("whatsapp", "+255 000 000 000"),
        ("facebook", "https://facebook.com/"),
        ("instagram", "https://instagram.com/"),
        ("tiktok", "https://tiktok.com/"),
        ("youtube", "https://youtube.com/"),
        ("donation_number", "351954500"),
        ("donation_name", "Caring Heart Vision"),
        ("map_embed", "https://www.google.com/maps?q=Mbeya,Tanzania&output=embed"),
    ]:
        _set_setting_if_missing(conn, k, v)

    if _count(conn, "programs") == 0:
        programs = [
            ("orphan-vulnerable-children", "Orphan and Vulnerable Children Support", "Msaada kwa Watoto Yatima na Walio katika Mazingira Magumu",
             "Providing care, protection, and hope for children in vulnerable circumstances.",
             "Kutoa huduma, ulinzi, na matumaini kwa watoto walio katika mazingira magumu.",
             "We support orphaned and vulnerable children through compassionate outreach, basic needs assistance, mentorship, and connection to education and community support systems.",
             "Tunawasaidia watoto yatima na walio katika mazingira magumu kupitia huduma za huruma, msaada wa mahitaji ya msingi, ushauri nasaha, na kuwaunganisha na elimu na mifumo ya msaada wa jamii.",
             "https://images.unsplash.com/photo-1488521787991-ed7bbaae773c?auto=format&fit=crop&w=1200&q=80", 1),
            ("disability-support", "Disability Support", "Msaada kwa Watu wenye Ulemavu",
             "Promoting dignity, inclusion, and practical support for people living with disabilities.",
             "Kukuza utu, ushirikishwaji, na msaada wa vitendo kwa watu wenye ulemavu.",
             "Our disability support program works to reduce stigma, improve access to support, and stand alongside people living with disabilities and their families with respect and compassion.",
             "Mpango wetu wa msaada kwa watu wenye ulemavu unalenga kupunguza unyanyapaa, kuboresha upatikanaji wa msaada, na kusimama pamoja na watu wenye ulemavu na familia zao kwa heshima na huruma.",
             "https://images.unsplash.com/photo-1576765608535-5f04d1e3f289?auto=format&fit=crop&w=1200&q=80", 2),
            ("prison-outreach", "Prison Outreach Programs", "Huduma za Mahabusu",
             "Bringing hope, dignity, and humanitarian care to people in prison.",
             "Kuleta matumaini, utu, na huduma za kibinadamu kwa walioko gerezani.",
             "We conduct respectful prison outreach visits that provide humanitarian support, encouragement, and dignity-affirming care in coordination with relevant authorities.",
             "Tunafanya ziara za huduma gerezani kwa heshima zinazotoa msaada wa kibinadamu, faraja, na huduma zinazothibitisha utu kwa uratibu na mamlaka husika.",
             "https://images.unsplash.com/photo-1529390079861-591de354faf5?auto=format&fit=crop&w=1200&q=80", 3),
            ("community-outreach", "Community Outreach", "Huduma za Jamii",
             "Meeting communities where they are with practical support and compassion.",
             "Kukutana na jamii pale zilipo kwa msaada wa vitendo na huruma.",
             "Through community outreach, we identify needs, deliver support, and build relationships that strengthen families and neighborhoods across Mbeya and beyond.",
             "Kupitia huduma za jamii, tunatambua mahitaji, kutoa msaada, na kujenga uhusiano unaoimarisha familia na mitaa katika Mbeya na kwingineko.",
             "https://images.unsplash.com/photo-1469571486292-0ba58a3f068b?auto=format&fit=crop&w=1200&q=80", 4),
            ("education-school-support", "Education and School Support", "Msaada wa Elimu na Shule",
             "Helping children stay in school and learn with confidence.",
             "Kuwasaidia watoto kubaki shuleni na kujifunza kwa ujasiri.",
             "We support learners with school essentials, encouragement, and community-based follow-up so that vulnerable children have a fair chance to learn and thrive.",
             "Tunawasaidia wanafunzi kwa vifaa vya shule, kutiwa moyo, na ufuatiliaji wa kijamii ili watoto walio katika mazingira magumu wapate nafasi sawa ya kujifunza na kustawi.",
             "https://images.unsplash.com/photo-1503676260728-1c00da094a0b?auto=format&fit=crop&w=1200&q=80", 5),
            ("humanitarian-assistance", "Humanitarian Assistance", "Msaada wa Kibinadamu",
             "Responding to urgent needs with care, dignity, and accountability.",
             "Kujibu mahitaji ya dharura kwa huruma, utu, na uwajibikaji.",
             "We provide humanitarian assistance to individuals and families facing hardship, focusing on practical help that respects dignity and builds hope.",
             "Tunatoa msaada wa kibinadamu kwa watu binafsi na familia zinazokabiliwa na ugumu, tukilenga msaada wa vitendo unaoheshimu utu na kujenga matumaini.",
             "https://images.unsplash.com/photo-1532629345422-7515f3d16bb6?auto=format&fit=crop&w=1200&q=80", 6),
        ]
        conn.executemany(
            """INSERT INTO programs(slug,title_en,title_sw,summary_en,summary_sw,description_en,description_sw,image_url,sort_order,status)
               VALUES(?,?,?,?,?,?,?,?,?,'published')""",
            programs,
        )

    if _count(conn, "products") == 0:
        conn.execute(
            """INSERT INTO products(name_en,name_sw,description_en,description_sw,price,currency,image_url,category,availability)
               VALUES(?,?,?,?,?,?,?,?,?),(?,?,?,?,?,?,?,?,?)""",
            (
                "Caring Heart Vision Foundation T-shirt", "Fulana ya Caring Heart Vision Foundation",
                "Official foundation T-shirt. Wear it to support and spread the message of compassion.",
                "Fulana rasmi ya taasisi. Va kuunga mkono na kueneza ujumbe wa huruma.",
                15000, "TZS",
                "https://images.unsplash.com/photo-1521572163474-6864f9cf17ab?auto=format&fit=crop&w=1200&q=80",
                "merchandise", "in_stock",
                "Foundation Juice", "Juisi ya Taasisi",
                "Refreshing foundation juice. Every purchase supports our community activities.",
                "Juisi yenye kuburudisha ya taasisi. Kila ununuzi unaunga mkono shughuli zetu za jamii.",
                1500, "TZS",
                "https://images.unsplash.com/photo-1600271886742-f049cd451bba?auto=format&fit=crop&w=1200&q=80",
                "beverage", "in_stock",
            ),
        )

    if _count(conn, "impact_stats") == 0:
        conn.executemany(
            """INSERT INTO impact_stats(label_en,label_sw,value,suffix,period,source,verification_status,public_visible,sort_order)
               VALUES(?,?,?,?,?,?,?,1,?)""",
            [
                ("Programs Established", "Miradi Iliyoanzishwa", 6, "", "2025-2026", "Foundation program plan", "verified", 1),
                ("Community Focus Areas", "Maeneo ya Kuzingatia Jamii", 6, "", "2025-2026", "Foundation strategic focus", "verified", 2),
                ("Hearts Committed to Serve", "Mioyo Iliyojitolea Kuhudumia", 1, "+", "2026", "Founding commitment", "verified", 3),
                ("Years of Compassion in Action", "Miaka ya Huruma kwa Vitendo", 1, "", "Since Dec 2025", "Foundation establishment record", "verified", 4),
            ],
        )

    conn.commit()
