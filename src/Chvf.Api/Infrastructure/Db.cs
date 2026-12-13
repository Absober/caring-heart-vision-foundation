using Microsoft.Data.Sqlite;

namespace Chvf.Api.Infrastructure;

public static class Db
{
    public static string ResolvePath()
    {
        var fromEnv = Environment.GetEnvironmentVariable("CHVF_DB_PATH");
        if (!string.IsNullOrWhiteSpace(fromEnv)) return Path.GetFullPath(fromEnv);
        return Path.Combine(AppContext.BaseDirectory, "data", "chvf.db");
    }

    public static SqliteConnection Open(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var conn = new SqliteConnection($"Data Source={path}");
        conn.Open();
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "PRAGMA journal_mode=WAL; PRAGMA foreign_keys=ON; PRAGMA busy_timeout=5000;";
            cmd.ExecuteNonQuery();
        }
        return conn;
    }

    public static void Init(SqliteConnection db)
    {
        Exec(db, @"
        CREATE TABLE IF NOT EXISTS users (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            name TEXT NOT NULL,
            email TEXT NOT NULL UNIQUE,
            password_hash TEXT NOT NULL,
            role TEXT NOT NULL CHECK(role IN ('founder','chairperson')),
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
        ");
    }

    public static void Exec(SqliteConnection db, string sql)
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    public static void Seed(SqliteConnection db)
    {
        // default settings
        SetSettingIfMissing(db, "org_name", "Caring Heart Vision Foundation");
        SetSettingIfMissing(db, "motto", "From Our Heart to Their Hands.");
        SetSettingIfMissing(db, "location", "Mbeya, Tanzania");
        SetSettingIfMissing(db, "phone", "+255 000 000 000");
        SetSettingIfMissing(db, "email", "info@caringheartvision.org");
        SetSettingIfMissing(db, "whatsapp", "+255 000 000 000");
        SetSettingIfMissing(db, "facebook", "https://facebook.com/");
        SetSettingIfMissing(db, "instagram", "https://instagram.com/");
        SetSettingIfMissing(db, "tiktok", "https://tiktok.com/");
        SetSettingIfMissing(db, "youtube", "https://youtube.com/");
        SetSettingIfMissing(db, "donation_number", "351954500");
        SetSettingIfMissing(db, "donation_name", "Caring Heart Vision");
        SetSettingIfMissing(db, "map_embed", "https://www.google.com/maps?q=Mbeya,Tanzania&output=embed");

        if (Count(db, "programs") == 0)
        {
            InsertProgram(db, "orphan-vulnerable-children", "Orphan and Vulnerable Children Support", "Msaada kwa Watoto Yatima na Walio katika Mazingira Magumu",
                "Providing care, protection, and hope for children in vulnerable circumstances.",
                "Kutoa huduma, ulinzi, na matumaini kwa watoto walio katika mazingira magumu.",
                "We support orphaned and vulnerable children through compassionate outreach, basic needs assistance, mentorship, and connection to education and community support systems.",
                "Tunawasaidia watoto yatima na walio katika mazingira magumu kupitia huduma za huruma, msaada wa mahitaji ya msingi, ushauri nasaha, na kuwaunganisha na elimu na mifumo ya msaada wa jamii.",
                "https://images.unsplash.com/photo-1488521787991-ed7bbaae773c?auto=format&fit=crop&w=1200&q=80", 1);
            InsertProgram(db, "disability-support", "Disability Support", "Msaada kwa Watu wenye Ulemavu",
                "Promoting dignity, inclusion, and practical support for people living with disabilities.",
                "Kukuza utu, ushirikishwaji, na msaada wa vitendo kwa watu wenye ulemavu.",
                "Our disability support program works to reduce stigma, improve access to support, and stand alongside people living with disabilities and their families with respect and compassion.",
                "Mpango wetu wa msaada kwa watu wenye ulemavu unalenga kupunguza unyanyapaa, kuboresha upatikanaji wa msaada, na kusimama pamoja na watu wenye ulemavu na familia zao kwa heshima na huruma.",
                "https://images.unsplash.com/photo-1576765608535-5f04d1e3f289?auto=format&fit=crop&w=1200&q=80", 2);
            InsertProgram(db, "prison-outreach", "Prison Outreach Programs", "Huduma za Mahabusu",
                "Bringing hope, dignity, and humanitarian care to people in prison.",
                "Kuleta matumaini, utu, na huduma za kibinadamu kwa walioko gerezani.",
                "We conduct respectful prison outreach visits that provide humanitarian support, encouragement, and dignity-affirming care in coordination with relevant authorities.",
                "Tunafanya ziara za huduma gerezani kwa heshima zinazotoa msaada wa kibinadamu, faraja, na huduma zinazothibitisha utu kwa uratibu na mamlaka husika.",
                "https://images.unsplash.com/photo-1529390079861-591de354faf5?auto=format&fit=crop&w=1200&q=80", 3);
            InsertProgram(db, "community-outreach", "Community Outreach", "Huduma za Jamii",
                "Meeting communities where they are with practical support and compassion.",
                "Kukutana na jamii pale zilipo kwa msaada wa vitendo na huruma.",
                "Through community outreach, we identify needs, deliver support, and build relationships that strengthen families and neighborhoods across Mbeya and beyond.",
                "Kupitia huduma za jamii, tunatambua mahitaji, kutoa msaada, na kujenga uhusiano unaoimarisha familia na mitaa katika Mbeya na kwingineko.",
                "https://images.unsplash.com/photo-1469571486292-0ba58a3f068b?auto=format&fit=crop&w=1200&q=80", 4);
            InsertProgram(db, "education-school-support", "Education and School Support", "Msaada wa Elimu na Shule",
                "Helping children stay in school and learn with confidence.",
                "Kuwasaidia watoto kubaki shuleni na kujifunza kwa ujasiri.",
                "We support learners with school essentials, encouragement, and community-based follow-up so that vulnerable children have a fair chance to learn and thrive.",
                "Tunawasaidia wanafunzi kwa vifaa vya shule, kutiwa moyo, na ufuatiliaji wa kijamii ili watoto walio katika mazingira magumu wapate nafasi sawa ya kujifunza na kustawi.",
                "https://images.unsplash.com/photo-1503676260728-1c00da094a0b?auto=format&fit=crop&w=1200&q=80", 5);
            InsertProgram(db, "humanitarian-assistance", "Humanitarian Assistance", "Msaada wa Kibinadamu",
                "Responding to urgent needs with care, dignity, and accountability.",
                "Kujibu mahitaji ya dharura kwa huruma, utu, na uwajibikaji.",
                "We provide humanitarian assistance to individuals and families facing hardship, focusing on practical help that respects dignity and builds hope.",
                "Tunatoa msaada wa kibinadamu kwa watu binafsi na familia zinazokabiliwa na ugumu, tukilenga msaada wa vitendo unaoheshimu utu na kujenga matumaini.",
                "https://images.unsplash.com/photo-1532629345422-7515f3d16bb6?auto=format&fit=crop&w=1200&q=80", 6);
        }

        if (Count(db, "products") == 0)
        {
            Exec(db, @"INSERT INTO products(name_en,name_sw,description_en,description_sw,price,currency,image_url,category,availability)
                VALUES('Caring Heart Vision Foundation T-shirt','Fulana ya Caring Heart Vision Foundation','Official foundation T-shirt. Wear it to support and spread the message of compassion.','Fulana rasmi ya taasisi. Va kuunga mkono na kueneza ujumbe wa huruma.',15000,'TZS','https://images.unsplash.com/photo-1521572163474-6864f9cf17ab?auto=format&fit=crop&w=1200&q=80','merchandise','in_stock'),
                      ('Foundation Juice','Juisi ya Taasisi','Refreshing foundation juice. Every purchase supports our community activities.','Juisi yenye kuburudisha ya taasisi. Kila ununuzi unaunga mkono shughuli zetu za jamii.',1500,'TZS','https://images.unsplash.com/photo-1600271886742-f049cd451bba?auto=format&fit=crop&w=1200&q=80','beverage','in_stock');");
        }

        if (Count(db, "impact_stats") == 0)
        {
            Exec(db, @"INSERT INTO impact_stats(label_en,label_sw,value,suffix,period,source,verification_status,public_visible,sort_order)
                VALUES('Programs Established','Miradi Iliyoanzishwa',6,'','2025-2026','Foundation program plan','verified',1,1),
                      ('Community Focus Areas','Maeneo ya Kuzingatia Jamii',6,'','2025-2026','Foundation strategic focus','verified',1,2),
                      ('Hearts Committed to Serve','Mioyo Iliyojitolea Kuhudumia',1,'+','2026','Founding commitment','verified',1,3),
                      ('Years of Compassion in Action','Miaka ya Huruma kwa Vitendo',1,'','Since Dec 2025','Foundation establishment record','verified',1,4);");
        }
    }

    private static void InsertProgram(SqliteConnection db, string slug, string en, string sw, string sumEn, string sumSw, string descEn, string descSw, string img, int order)
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = @"INSERT INTO programs(slug,title_en,title_sw,summary_en,summary_sw,description_en,description_sw,image_url,sort_order,status)
            VALUES($slug,$en,$sw,$sumEn,$sumSw,$descEn,$descSw,$img,$order,'published')";
        cmd.Parameters.AddWithValue("$slug", slug);
        cmd.Parameters.AddWithValue("$en", en);
        cmd.Parameters.AddWithValue("$sw", sw);
        cmd.Parameters.AddWithValue("$sumEn", sumEn);
        cmd.Parameters.AddWithValue("$sumSw", sumSw);
        cmd.Parameters.AddWithValue("$descEn", descEn);
        cmd.Parameters.AddWithValue("$descSw", descSw);
        cmd.Parameters.AddWithValue("$img", img);
        cmd.Parameters.AddWithValue("$order", order);
        cmd.ExecuteNonQuery();
    }

    public static void SetSettingIfMissing(SqliteConnection db, string key, string value)
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = "INSERT OR IGNORE INTO site_settings(key,value) VALUES($k,$v)";
        cmd.Parameters.AddWithValue("$k", key);
        cmd.Parameters.AddWithValue("$v", value);
        cmd.ExecuteNonQuery();
    }

    public static int Count(SqliteConnection db, string table)
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = $"SELECT COUNT(*) FROM {table}";
        return Convert.ToInt32(cmd.ExecuteScalar());
    }
}
