using System.Text.Json;
using Microsoft.Data.Sqlite;
using System.Security.Cryptography;
using Chvf.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var dbPath = Db.ResolvePath();
using (var init = Db.Open(dbPath))
{
    Db.Init(init);
    Db.Seed(init);
}

app.UseDefaultFiles();
app.UseStaticFiles();

static JsonSerializerOptions J() => new(JsonSerializerDefaults.Web);

static SqliteConnection Conn(string path) => Db.Open(path);

static IResult Bad(string message, int status = 400) => Results.Json(new { ok = false, message }, statusCode: status);
static IResult Ok(object? data = null) => Results.Json(new { ok = true, data });

static AuthUser? GetUser(HttpContext ctx, string dbPath)
{
    if (!ctx.Request.Cookies.TryGetValue("chvf_session", out var sid) || string.IsNullOrWhiteSpace(sid)) return null;
    using var db = Conn(dbPath);
    using var cmd = db.CreateCommand();
    cmd.CommandText = @"SELECT u.id,u.name,u.email,u.role FROM sessions s JOIN users u ON u.id=s.user_id
                        WHERE s.id=$id AND s.expires_at > datetime('now') AND u.is_active=1";
    cmd.Parameters.AddWithValue("$id", sid);
    using var r = cmd.ExecuteReader();
    if (!r.Read()) return null;
    return new AuthUser(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3));
}

static IResult? RequireAdmin(HttpContext ctx, string dbPath, out AuthUser? user)
{
    user = GetUser(ctx, dbPath);
    if (user is null) return Bad("Authentication required.", 401);
    return null;
}

static bool CheckCsrf(HttpContext ctx, string dbPath)
{
    if (!ctx.Request.Cookies.TryGetValue("chvf_session", out var sid)) return false;
    var header = ctx.Request.Headers["X-CSRF-Token"].ToString();
    if (string.IsNullOrWhiteSpace(header)) return false;
    using var db = Conn(dbPath);
    using var cmd = db.CreateCommand();
    cmd.CommandText = "SELECT csrf_token FROM sessions WHERE id=$id AND expires_at > datetime('now')";
    cmd.Parameters.AddWithValue("$id", sid);
    var token = cmd.ExecuteScalar() as string;
    return token != null && CryptographicOperations.FixedTimeEquals(System.Text.Encoding.UTF8.GetBytes(token), System.Text.Encoding.UTF8.GetBytes(header));
}

static IResult? RequireAdminPost(HttpContext ctx, string dbPath, out AuthUser? user)
{
    var auth = RequireAdmin(ctx, dbPath, out user);
    if (auth != null) return auth;
    if (!CheckCsrf(ctx, dbPath)) { user = null; return Bad("Invalid CSRF token.", 403); }
    return null;
}

static void Audit(string dbPath, int? userId, string action, string entity, string entityId, string details, string ip)
{
    using var db = Conn(dbPath);
    using var cmd = db.CreateCommand();
    cmd.CommandText = "INSERT INTO audit_logs(user_id,action,entity_type,entity_id,details,ip_address) VALUES($u,$a,$e,$eid,$d,$ip)";
    cmd.Parameters.AddWithValue("$u", (object?)userId ?? DBNull.Value);
    cmd.Parameters.AddWithValue("$a", action); cmd.Parameters.AddWithValue("$e", entity);
    cmd.Parameters.AddWithValue("$eid", entityId); cmd.Parameters.AddWithValue("$d", details); cmd.Parameters.AddWithValue("$ip", ip);
    cmd.ExecuteNonQuery();
}

static string Ref(string prefix)
{
    var d = DateTime.UtcNow.ToString("yyyyMMdd");
    var r = Random.Shared.Next(10000, 99999);
    return $"{prefix}-{d}-{r}";
}

static Dictionary<string, object?> Row(SqliteDataReader r)
{
    var d = new Dictionary<string, object?>();
    for (int i = 0; i < r.FieldCount; i++) d[r.GetName(i)] = r.IsDBNull(i) ? null : r.GetValue(i);
    return d;
}

static List<Dictionary<string, object?>> Query(string dbPath, string sql, Action<SqliteCommand>? p = null)
{
    using var db = Conn(dbPath);
    using var cmd = db.CreateCommand();
    cmd.CommandText = sql;
    p?.Invoke(cmd);
    using var r = cmd.ExecuteReader();
    var list = new List<Dictionary<string, object?>>();
    while (r.Read()) list.Add(Row(r));
    return list;
}

static Dictionary<string, object?>? QueryOne(string dbPath, string sql, Action<SqliteCommand>? p = null)
    => Query(dbPath, sql, p).FirstOrDefault();

static int Exec(string dbPath, string sql, Action<SqliteCommand>? p = null)
{
    using var db = Conn(dbPath);
    using var cmd = db.CreateCommand();
    cmd.CommandText = sql;
    p?.Invoke(cmd);
    return cmd.ExecuteNonQuery();
}

static object Scalar(string dbPath, string sql, Action<SqliteCommand>? p = null)
{
    using var db = Conn(dbPath);
    using var cmd = db.CreateCommand();
    cmd.CommandText = sql;
    p?.Invoke(cmd);
    return cmd.ExecuteScalar() ?? DBNull.Value;
}

// ---------- PUBLIC API ----------
app.MapGet("/api/health", () => Ok(new { status = "healthy", time = DateTime.UtcNow }));

app.MapGet("/api/settings/public", () =>
{
    var rows = Query(dbPath, "SELECT key,value FROM site_settings");
    var d = new Dictionary<string, string>();
    foreach (var r in rows) d[r["key"]?.ToString() ?? ""] = r["value"]?.ToString() ?? "";
    // never expose secrets; these are public-safe
    return Ok(d);
});

app.MapGet("/api/programs", () =>
    Ok(Query(dbPath, "SELECT id,slug,title_en,title_sw,summary_en,summary_sw,description_en,description_sw,objectives_en,objectives_sw,target_en,target_sw,activities_en,activities_sw,image_url,status,sort_order FROM programs WHERE status='published' ORDER BY sort_order, id")));

app.MapGet("/api/programs/{slug}", (string slug) =>
{
    var p = QueryOne(dbPath, "SELECT * FROM programs WHERE slug=$s AND status='published'", c => c.Parameters.AddWithValue("$s", slug));
    return p is null ? Bad("Program not found.", 404) : Ok(p);
});

app.MapGet("/api/projects", (string? status, string? category, int? year) =>
{
    var sql = "SELECT * FROM projects WHERE 1=1";
    var list = new List<Action<SqliteCommand>>();
    if (!string.IsNullOrWhiteSpace(status)) { sql += " AND status=$status"; list.Add(c => c.Parameters.AddWithValue("$status", status)); }
    if (!string.IsNullOrWhiteSpace(category)) { sql += " AND category=$category"; list.Add(c => c.Parameters.AddWithValue("$category", category)); }
    if (year.HasValue) { sql += " AND strftime('%Y', COALESCE(start_date, created_at))=$year"; list.Add(c => c.Parameters.AddWithValue("$year", year.Value.ToString())); }
    sql += " ORDER BY CASE status WHEN 'ongoing' THEN 1 WHEN 'planned' THEN 2 ELSE 3 END, COALESCE(start_date, created_at) DESC";
    return Ok(Query(dbPath, sql, c => { foreach (var a in list) a(c); }));
});

app.MapGet("/api/projects/{id:int}", (int id) =>
{
    var p = QueryOne(dbPath, "SELECT * FROM projects WHERE id=$id", c => c.Parameters.AddWithValue("$id", id));
    if (p is null) return Bad("Project not found.", 404);
    var activities = Query(dbPath, "SELECT * FROM activities WHERE project_id=$id ORDER BY activity_date DESC, id DESC", c => c.Parameters.AddWithValue("$id", id));
    p["activities"] = activities;
    return Ok(p);
});

app.MapGet("/api/events", (string? status) =>
{
    var sql = "SELECT * FROM events WHERE 1=1";
    if (!string.IsNullOrWhiteSpace(status)) sql += " AND status=$s";
    sql += " ORDER BY CASE WHEN status='upcoming' THEN 0 WHEN status='ongoing' THEN 1 ELSE 2 END, COALESCE(event_date, created_at) DESC";
    return Ok(Query(dbPath, sql, c => { if (!string.IsNullOrWhiteSpace(status)) c.Parameters.AddWithValue("$s", status); }));
});

app.MapGet("/api/events/{id:int}", (int id) =>
{
    var e = QueryOne(dbPath, "SELECT * FROM events WHERE id=$id", c => c.Parameters.AddWithValue("$id", id));
    return e is null ? Bad("Event not found.", 404) : Ok(e);
});

app.MapPost("/api/events/{id:int}/register", async (HttpContext ctx, int id) =>
{
    var body = await JsonSerializer.DeserializeAsync<Dictionary<string, object?>>(ctx.Request.Body, J()) ?? new();
    string fullName = Security.Clean(body.GetValueOrDefault("full_name")?.ToString(), 120);
    string email = Security.Clean(body.GetValueOrDefault("email")?.ToString(), 120);
    string phone = Security.Clean(body.GetValueOrDefault("phone")?.ToString(), 60);
    string note = Security.Clean(body.GetValueOrDefault("note")?.ToString(), 1000);
    if (fullName.Length < 2) return Bad("Full name is required.");
    if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(phone)) return Bad("Email or phone is required.");
    if (!string.IsNullOrWhiteSpace(email) && !Security.IsEmail(email)) return Bad("Invalid email.");
    var ev = QueryOne(dbPath, "SELECT id,capacity,status FROM events WHERE id=$id", c => c.Parameters.AddWithValue("$id", id));
    if (ev is null) return Bad("Event not found.", 404);
    Exec(dbPath, "INSERT INTO event_registrations(event_id,full_name,email,phone,note) VALUES($eid,$n,$e,$p,$note)",
        c => { c.Parameters.AddWithValue("$eid", id); c.Parameters.AddWithValue("$n", fullName); c.Parameters.AddWithValue("$e", email); c.Parameters.AddWithValue("$p", phone); c.Parameters.AddWithValue("$note", note); });
    return Ok(new { message = "Registration received. We will contact you with details." });
});

app.MapGet("/api/news", (int? limit) =>
{
    var lim = Math.Clamp(limit ?? 20, 1, 100);
    return Ok(Query(dbPath, $"SELECT id,title_en,title_sw,summary_en,summary_sw,body_en,body_sw,category,image_url,status,published_at,created_at FROM news WHERE status='published' ORDER BY COALESCE(published_at, created_at) DESC LIMIT {lim}"));
});

app.MapGet("/api/news/{id:int}", (int id) =>
{
    var n = QueryOne(dbPath, "SELECT * FROM news WHERE id=$id AND status='published'", c => c.Parameters.AddWithValue("$id", id));
    return n is null ? Bad("News item not found.", 404) : Ok(n);
});

app.MapGet("/api/stories", () =>
    Ok(Query(dbPath, "SELECT id,title_en,title_sw,body_en,body_sw,image_url,published_at,created_at FROM stories WHERE status='published' AND consent_confirmed=1 AND safeguarding_reviewed=1 ORDER BY COALESCE(published_at,created_at) DESC")));

app.MapGet("/api/media", (string? kind) =>
{
    var sql = "SELECT * FROM media WHERE public_visible=1";
    if (!string.IsNullOrWhiteSpace(kind)) sql += " AND kind=$k";
    sql += " ORDER BY id DESC LIMIT 100";
    return Ok(Query(dbPath, sql, c => { if (!string.IsNullOrWhiteSpace(kind)) c.Parameters.AddWithValue("$k", kind); }));
});

app.MapGet("/api/impact", () =>
    Ok(Query(dbPath, "SELECT id,label_en,label_sw,value,suffix,period,source,verification_status,public_visible,sort_order FROM impact_stats WHERE public_visible=1 AND verification_status IN ('verified','approved') ORDER BY sort_order,id")));

app.MapGet("/api/leadership", () =>
    Ok(Query(dbPath, "SELECT id,full_name,position_en,position_sw,bio_en,bio_sw,responsibilities_en,responsibilities_sw,image_url,sort_order FROM leadership WHERE public_visible=1 ORDER BY sort_order,id")));

app.MapGet("/api/reports", () =>
    Ok(Query(dbPath, "SELECT id,title_en,title_sw,category,period,file_url,summary_en,summary_sw,published_at,created_at FROM reports WHERE public_visible=1 ORDER BY COALESCE(published_at,created_at) DESC")));

app.MapGet("/api/products", () =>
    Ok(Query(dbPath, "SELECT * FROM products WHERE availability != 'hidden' ORDER BY id")));

app.MapGet("/api/products/{id:int}", (int id) =>
{
    var p = QueryOne(dbPath, "SELECT * FROM products WHERE id=$id AND availability!='hidden'", c => c.Parameters.AddWithValue("$id", id));
    return p is null ? Bad("Product not found.", 404) : Ok(p);
});

// ---------- PUBLIC FORM SUBMISSIONS ----------
app.MapPost("/api/contact", async (HttpContext ctx) =>
{
    var b = await JsonSerializer.DeserializeAsync<Dictionary<string, object?>>(ctx.Request.Body, J()) ?? new();
    var name = Security.Clean(b.GetValueOrDefault("full_name")?.ToString(), 120);
    var email = Security.Clean(b.GetValueOrDefault("email")?.ToString(), 120);
    var phone = Security.Clean(b.GetValueOrDefault("phone")?.ToString(), 60);
    var subject = Security.Clean(b.GetValueOrDefault("subject")?.ToString(), 160);
    var message = Security.Clean(b.GetValueOrDefault("message")?.ToString(), 4000);
    if (name.Length < 2) return Bad("Full name is required.");
    if (message.Length < 10) return Bad("Please provide a message (at least 10 characters).");
    if (!string.IsNullOrWhiteSpace(email) && !Security.IsEmail(email)) return Bad("Invalid email address.");
    Exec(dbPath, "INSERT INTO contact_messages(full_name,email,phone,subject,message) VALUES($n,$e,$p,$s,$m)",
        c => { c.Parameters.AddWithValue("$n", name); c.Parameters.AddWithValue("$e", email); c.Parameters.AddWithValue("$p", phone); c.Parameters.AddWithValue("$s", subject); c.Parameters.AddWithValue("$m", message); });
    return Ok(new { message = "Thank you. Your message has been received. / Asante. Ujumbe wako umepokelewa." });
});

app.MapPost("/api/newsletter", async (HttpContext ctx) =>
{
    var b = await JsonSerializer.DeserializeAsync<Dictionary<string, object?>>(ctx.Request.Body, J()) ?? new();
    var email = Security.Clean(b.GetValueOrDefault("email")?.ToString(), 120).ToLowerInvariant();
    var name = Security.Clean(b.GetValueOrDefault("name")?.ToString(), 120);
    if (!Security.IsEmail(email)) return Bad("A valid email is required.");
    try {
        Exec(dbPath, "INSERT INTO newsletter_subscribers(email,name) VALUES($e,$n)", c => { c.Parameters.AddWithValue("$e", email); c.Parameters.AddWithValue("$n", name); });
    } catch { /* duplicate is fine */ }
    return Ok(new { message = "Subscribed successfully. / Umejiunga kikamilifu." });
});

app.MapPost("/api/donations", async (HttpContext ctx) =>
{
    var b = await JsonSerializer.DeserializeAsync<Dictionary<string, object?>>(ctx.Request.Body, J()) ?? new();
    var kind = Security.Clean(b.GetValueOrDefault("kind")?.ToString(), 30).ToLowerInvariant();
    if (string.IsNullOrWhiteSpace(kind)) kind = "pledge";
    var allowed = new[] { "pledge", "inquiry", "evidence" };
    if (!allowed.Contains(kind)) kind = "pledge";
    var donorName = Security.Clean(b.GetValueOrDefault("donor_name")?.ToString(), 120);
    var donorEmail = Security.Clean(b.GetValueOrDefault("donor_email")?.ToString(), 120);
    var donorPhone = Security.Clean(b.GetValueOrDefault("donor_phone")?.ToString(), 60);
    var method = Security.Clean(b.GetValueOrDefault("method")?.ToString(), 60);
    var campaign = Security.Clean(b.GetValueOrDefault("campaign")?.ToString(), 120);
    var message = Security.Clean(b.GetValueOrDefault("message")?.ToString(), 2000);
    var evidence = Security.Clean(b.GetValueOrDefault("evidence_note")?.ToString(), 2000);
    var currency = Security.Clean(b.GetValueOrDefault("currency")?.ToString(), 10); if (string.IsNullOrWhiteSpace(currency)) currency = "TZS";
    decimal? amount = null;
    if (decimal.TryParse(b.GetValueOrDefault("amount")?.ToString(), out var amt) && amt > 0) amount = amt;
    if (donorName.Length < 2) return Bad("Name is required.");
    if (string.IsNullOrWhiteSpace(donorEmail) && string.IsNullOrWhiteSpace(donorPhone)) return Bad("Email or phone is required.");
    if (!string.IsNullOrWhiteSpace(donorEmail) && !Security.IsEmail(donorEmail)) return Bad("Invalid email address.");
    var reference = Ref("CHV-DON");
    Exec(dbPath, @"INSERT INTO donations(reference,kind,donor_name,donor_email,donor_phone,amount,currency,method,campaign,message,evidence_note,status)
        VALUES($ref,$kind,$n,$e,$p,$amt,$cur,$m,$c,$msg,$ev,'submitted')",
        c => { c.Parameters.AddWithValue("$ref", reference); c.Parameters.AddWithValue("$kind", kind); c.Parameters.AddWithValue("$n", donorName);
            c.Parameters.AddWithValue("$e", donorEmail); c.Parameters.AddWithValue("$p", donorPhone); c.Parameters.AddWithValue("$amt", (object?)amount ?? DBNull.Value);
            c.Parameters.AddWithValue("$cur", currency); c.Parameters.AddWithValue("$m", method); c.Parameters.AddWithValue("$c", campaign);
            c.Parameters.AddWithValue("$msg", message); c.Parameters.AddWithValue("$ev", evidence); });
    return Ok(new { reference, message = "Thank you for your support. Your submission was received and will be reviewed by our team. / Asante kwa msaada wako. Ombi lako limepokelewa na litapitiwa na timu yetu." });
});

app.MapPost("/api/volunteers", async (HttpContext ctx) =>
{
    var b = await JsonSerializer.DeserializeAsync<Dictionary<string, object?>>(ctx.Request.Body, J()) ?? new();
    var name = Security.Clean(b.GetValueOrDefault("full_name")?.ToString(), 120);
    var email = Security.Clean(b.GetValueOrDefault("email")?.ToString(), 120);
    var phone = Security.Clean(b.GetValueOrDefault("phone")?.ToString(), 60);
    var location = Security.Clean(b.GetValueOrDefault("location")?.ToString(), 120);
    var interests = Security.Clean(b.GetValueOrDefault("interests")?.ToString(), 500);
    var skills = Security.Clean(b.GetValueOrDefault("skills")?.ToString(), 1000);
    var availability = Security.Clean(b.GetValueOrDefault("availability")?.ToString(), 200);
    var motivation = Security.Clean(b.GetValueOrDefault("motivation")?.ToString(), 2000);
    var consentValue = b.GetValueOrDefault("consent")?.ToString();
    var consent = string.Equals(consentValue, "true", StringComparison.OrdinalIgnoreCase) || consentValue == "1";
    if (name.Length < 2) return Bad("Full name is required.");
    if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(phone)) return Bad("Email or phone is required.");
    if (!string.IsNullOrWhiteSpace(email) && !Security.IsEmail(email)) return Bad("Invalid email.");
    if (!consent) return Bad("Please confirm consent to be contacted.");
    Exec(dbPath, @"INSERT INTO volunteers(full_name,email,phone,location,interests,skills,availability,motivation,consent)
        VALUES($n,$e,$p,$l,$i,$s,$a,$m,$c)",
        c => { c.Parameters.AddWithValue("$n", name); c.Parameters.AddWithValue("$e", email); c.Parameters.AddWithValue("$p", phone); c.Parameters.AddWithValue("$l", location);
            c.Parameters.AddWithValue("$i", interests); c.Parameters.AddWithValue("$s", skills); c.Parameters.AddWithValue("$a", availability); c.Parameters.AddWithValue("$m", motivation); c.Parameters.AddWithValue("$c", consent ? 1 : 0); });
    return Ok(new { message = "Thank you for volunteering! We will review your application and contact you. / Asante kwa kujitolea!" });
});

app.MapPost("/api/partnerships", async (HttpContext ctx) =>
{
    var b = await JsonSerializer.DeserializeAsync<Dictionary<string, object?>>(ctx.Request.Body, J()) ?? new();
    var org = Security.Clean(b.GetValueOrDefault("organization_name")?.ToString(), 160);
    var person = Security.Clean(b.GetValueOrDefault("contact_person")?.ToString(), 120);
    var email = Security.Clean(b.GetValueOrDefault("email")?.ToString(), 120);
    var phone = Security.Clean(b.GetValueOrDefault("phone")?.ToString(), 60);
    var type = Security.Clean(b.GetValueOrDefault("partnership_type")?.ToString(), 120);
    var message = Security.Clean(b.GetValueOrDefault("message")?.ToString(), 3000);
    var consentValue = b.GetValueOrDefault("consent")?.ToString();
    var consent = string.Equals(consentValue, "true", StringComparison.OrdinalIgnoreCase) || consentValue == "1";
    if (org.Length < 2) return Bad("Organization or name is required.");
    if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(phone)) return Bad("Email or phone is required.");
    if (!string.IsNullOrWhiteSpace(email) && !Security.IsEmail(email)) return Bad("Invalid email.");
    if (!consent) return Bad("Please confirm consent to be contacted.");
    Exec(dbPath, @"INSERT INTO partnerships(organization_name,contact_person,email,phone,partnership_type,message,consent)
        VALUES($o,$p,$e,$ph,$t,$m,$c)",
        c => { c.Parameters.AddWithValue("$o", org); c.Parameters.AddWithValue("$p", person); c.Parameters.AddWithValue("$e", email); c.Parameters.AddWithValue("$ph", phone);
            c.Parameters.AddWithValue("$t", type); c.Parameters.AddWithValue("$m", message); c.Parameters.AddWithValue("$c", consent ? 1 : 0); });
    return Ok(new { message = "Partnership inquiry received. We will get back to you. / Ombi la ushirikiano limepokelewa." });
});

app.MapPost("/api/orders", async (HttpContext ctx) =>
{
    var b = await JsonSerializer.DeserializeAsync<Dictionary<string, object?>>(ctx.Request.Body, J()) ?? new();
    var name = Security.Clean(b.GetValueOrDefault("customer_name")?.ToString(), 120);
    var email = Security.Clean(b.GetValueOrDefault("customer_email")?.ToString(), 120);
    var phone = Security.Clean(b.GetValueOrDefault("customer_phone")?.ToString(), 60);
    var location = Security.Clean(b.GetValueOrDefault("customer_location")?.ToString(), 200);
    var note = Security.Clean(b.GetValueOrDefault("note")?.ToString(), 1000);
    if (name.Length < 2) return Bad("Name is required.");
    if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(phone)) return Bad("Email or phone is required.");
    if (!string.IsNullOrWhiteSpace(email) && !Security.IsEmail(email)) return Bad("Invalid email.");
    var itemsRaw = b.GetValueOrDefault("items");
    if (itemsRaw is not JsonElement itemsEl || itemsEl.ValueKind != JsonValueKind.Array) return Bad("Order items are required.");
    var items = new List<(int productId, int qty)>();
    foreach (var it in itemsEl.EnumerateArray())
    {
        var pid = it.TryGetProperty("product_id", out var pEl) && pEl.TryGetInt32(out var pv) ? pv : 0;
        var qty = it.TryGetProperty("quantity", out var qEl) && qEl.TryGetInt32(out var qv) ? qv : 0;
        if (pid > 0 && qty > 0) items.Add((pid, Math.Clamp(qty, 1, 100)));
    }
    if (items.Count == 0) return Bad("Please select at least one product.");
    // calculate total from DB
    decimal total = 0;
    var resolved = new List<(int id,string name,decimal price,int qty)>();
    using (var db = Conn(dbPath))
    {
        foreach (var it in items)
        {
            using var cmd = db.CreateCommand();
            cmd.CommandText = "SELECT id,name_en,price,currency,availability FROM products WHERE id=$id";
            cmd.Parameters.AddWithValue("$id", it.productId);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return Bad($"Product {it.productId} not found.");
            var avail = r.GetString(4);
            if (avail != "in_stock") return Bad($"Product '{r.GetString(1)}' is not available.");
            var price = Convert.ToDecimal(r.GetDouble(2));
            resolved.Add((r.GetInt32(0), r.GetString(1), price, it.qty));
            total += price * it.qty;
        }
        var reference = Ref("CHV-ORD");
        using (var tx = db.BeginTransaction())
        {
            long orderId;
            using (var cmd = db.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = @"INSERT INTO orders(reference,customer_name,customer_email,customer_phone,customer_location,note,total_amount,currency,status)
                    VALUES($ref,$n,$e,$p,$l,$note,$t,'TZS','pending');";
                cmd.Parameters.AddWithValue("$ref", reference); cmd.Parameters.AddWithValue("$n", name); cmd.Parameters.AddWithValue("$e", email);
                cmd.Parameters.AddWithValue("$p", phone); cmd.Parameters.AddWithValue("$l", location); cmd.Parameters.AddWithValue("$note", note); cmd.Parameters.AddWithValue("$t", (double)total);
                cmd.ExecuteNonQuery();
            }
            using (var idCmd = db.CreateCommand()) { idCmd.Transaction = tx; idCmd.CommandText = "SELECT last_insert_rowid();"; orderId = Convert.ToInt64(idCmd.ExecuteScalar()); }
            foreach (var it in resolved)
            {
                using var ic = db.CreateCommand();
                ic.Transaction = tx;
                ic.CommandText = "INSERT INTO order_items(order_id,product_id,product_name,quantity,unit_price,line_total) VALUES($o,$pid,$pn,$q,$u,$lt)";
                ic.Parameters.AddWithValue("$o", orderId); ic.Parameters.AddWithValue("$pid", it.id); ic.Parameters.AddWithValue("$pn", it.name);
                ic.Parameters.AddWithValue("$q", it.qty); ic.Parameters.AddWithValue("$u", (double)it.price); ic.Parameters.AddWithValue("$lt", (double)(it.price * it.qty));
                ic.ExecuteNonQuery();
            }
            tx.Commit();
        }
        return Ok(new { reference, total, currency = "TZS", message = "Order received. We will contact you to confirm payment and delivery. / Oda imepokelewa. Tutawasiliana nawe kuthibitisha malipo na uwasilishaji." });
    }
});

// ---------- AUTH ----------
app.MapGet("/api/auth/status", () =>
{
    using var db = Conn(dbPath);
    var count = Convert.ToInt32(new SqliteCommand("SELECT COUNT(*) FROM users", db).ExecuteScalar());
    return Ok(new { hasUsers = count > 0 });
});

app.MapPost("/api/auth/setup", async (HttpContext ctx) =>
{
    using var db = Conn(dbPath);
    var count = Convert.ToInt32(new SqliteCommand("SELECT COUNT(*) FROM users", db).ExecuteScalar());
    if (count > 0) return Bad("Setup already completed.", 409);
    var b = await JsonSerializer.DeserializeAsync<Dictionary<string, object?>>(ctx.Request.Body, J()) ?? new();
    var name = Security.Clean(b.GetValueOrDefault("name")?.ToString(), 120);
    var email = Security.Clean(b.GetValueOrDefault("email")?.ToString(), 120).ToLowerInvariant();
    var password = b.GetValueOrDefault("password")?.ToString() ?? "";
    var role = Security.Clean(b.GetValueOrDefault("role")?.ToString(), 30).ToLowerInvariant();
    if (role != "founder" && role != "chairperson") role = "founder";
    if (name.Length < 2) return Bad("Name is required.");
    if (!Security.IsEmail(email)) return Bad("Valid email required.");
    if (password.Length < 10) return Bad("Password must be at least 10 characters.");
    var hash = Security.HashPassword(password);
    using (var cmd = db.CreateCommand())
    {
        cmd.CommandText = "INSERT INTO users(name,email,password_hash,role) VALUES($n,$e,$p,$r)";
        cmd.Parameters.AddWithValue("$n", name); cmd.Parameters.AddWithValue("$e", email); cmd.Parameters.AddWithValue("$p", hash); cmd.Parameters.AddWithValue("$r", role);
        cmd.ExecuteNonQuery();
    }
    Audit(dbPath, null, "setup.create_admin", "user", email, $"Initial {role} account created", ctx.Connection.RemoteIpAddress?.ToString() ?? "");
    return Ok(new { message = "Administrator account created. You can now sign in." });
});

app.MapPost("/api/auth/login", async (HttpContext ctx) =>
{
    var b = await JsonSerializer.DeserializeAsync<Dictionary<string, object?>>(ctx.Request.Body, J()) ?? new();
    var email = Security.Clean(b.GetValueOrDefault("email")?.ToString(), 120).ToLowerInvariant();
    var password = b.GetValueOrDefault("password")?.ToString() ?? "";
    using var db = Conn(dbPath);
    using var cmd = db.CreateCommand();
    cmd.CommandText = "SELECT id,name,email,password_hash,role,is_active FROM users WHERE email=$e";
    cmd.Parameters.AddWithValue("$e", email);
    using var r = cmd.ExecuteReader();
    if (!r.Read()) return Bad("Invalid email or password.", 401);
    var id = r.GetInt32(0); var name = r.GetString(1); var em = r.GetString(2); var hash = r.GetString(3); var role = r.GetString(4); var active = r.GetInt32(5);
    if (active != 1) return Bad("Account is disabled.", 403);
    if (!Security.VerifyPassword(password, hash)) return Bad("Invalid email or password.", 401);
    var sid = Security.NewToken();
    var csrf = Security.NewToken();
    var expires = DateTime.UtcNow.AddHours(8);
    using (var ins = db.CreateCommand())
    {
        ins.CommandText = "INSERT INTO sessions(id,user_id,csrf_token,expires_at) VALUES($id,$u,$c,$e)";
        ins.Parameters.AddWithValue("$id", sid); ins.Parameters.AddWithValue("$u", id); ins.Parameters.AddWithValue("$c", csrf); ins.Parameters.AddWithValue("$e", expires.ToString("yyyy-MM-dd HH:mm:ss"));
        ins.ExecuteNonQuery();
    }
    ctx.Response.Cookies.Append("chvf_session", sid, new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax, Secure = ctx.Request.IsHttps, Expires = expires, Path = "/" });
    Audit(dbPath, id, "auth.login", "user", id.ToString(), "Admin signed in", ctx.Connection.RemoteIpAddress?.ToString() ?? "");
    return Ok(new { user = new { id, name, email = em, role }, csrf });
});

app.MapPost("/api/auth/logout", (HttpContext ctx) =>
{
    if (ctx.Request.Cookies.TryGetValue("chvf_session", out var sid) && !string.IsNullOrWhiteSpace(sid))
    {
        Exec(dbPath, "DELETE FROM sessions WHERE id=$id", c => c.Parameters.AddWithValue("$id", sid));
    }
    ctx.Response.Cookies.Delete("chvf_session", new CookieOptions { Path = "/" });
    return Ok(new { message = "Signed out." });
});

app.MapGet("/api/auth/me", (HttpContext ctx) =>
{
    var user = GetUser(ctx, dbPath);
    if (user is null) return Bad("Not authenticated.", 401);
    string? csrf = null;
    if (ctx.Request.Cookies.TryGetValue("chvf_session", out var sid))
    {
        using var db = Conn(dbPath); using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT csrf_token FROM sessions WHERE id=$id"; cmd.Parameters.AddWithValue("$id", sid);
        csrf = cmd.ExecuteScalar() as string;
    }
    return Ok(new { user = new { user.Id, user.Name, user.Email, user.Role }, csrf });
});

// ---------- ADMIN: DASHBOARD ----------
app.MapGet("/api/admin/stats", (HttpContext ctx) =>
{
    var guard = RequireAdmin(ctx, dbPath, out var user); if (guard != null) return guard;
    using var db = Conn(dbPath);
    int C(string sql) { using var c = db.CreateCommand(); c.CommandText = sql; return Convert.ToInt32(c.ExecuteScalar()); }
    var stats = new {
        projects = C("SELECT COUNT(*) FROM projects"),
        activeProjects = C("SELECT COUNT(*) FROM projects WHERE status='ongoing'"),
        completedProjects = C("SELECT COUNT(*) FROM projects WHERE status='completed'"),
        volunteers = C("SELECT COUNT(*) FROM volunteers"),
        pendingVolunteers = C("SELECT COUNT(*) FROM volunteers WHERE status='pending'"),
        donations = C("SELECT COUNT(*) FROM donations"),
        pendingDonations = C("SELECT COUNT(*) FROM donations WHERE status='submitted'"),
        verifiedDonations = C("SELECT COUNT(*) FROM donations WHERE status IN ('verified','approved')"),
        upcomingEvents = C("SELECT COUNT(*) FROM events WHERE status='upcoming'"),
        contactMessages = C("SELECT COUNT(*) FROM contact_messages WHERE status='new'"),
        orders = C("SELECT COUNT(*) FROM orders"),
        pendingOrders = C("SELECT COUNT(*) FROM orders WHERE status='pending'"),
        newsletter = C("SELECT COUNT(*) FROM newsletter_subscribers WHERE status='active'"),
        partnerships = C("SELECT COUNT(*) FROM partnerships"),
        programs = C("SELECT COUNT(*) FROM programs")
    };
    return Ok(stats);
});

// ---------- ADMIN: GENERIC LISTS ----------
app.MapGet("/api/admin/donations", (HttpContext ctx) => { var g = RequireAdmin(ctx, dbPath, out _); if (g != null) return g; return Ok(Query(dbPath, "SELECT * FROM donations ORDER BY created_at DESC LIMIT 500")); });
app.MapGet("/api/admin/volunteers", (HttpContext ctx) => { var g = RequireAdmin(ctx, dbPath, out _); if (g != null) return g; return Ok(Query(dbPath, "SELECT * FROM volunteers ORDER BY created_at DESC LIMIT 500")); });
app.MapGet("/api/admin/partnerships", (HttpContext ctx) => { var g = RequireAdmin(ctx, dbPath, out _); if (g != null) return g; return Ok(Query(dbPath, "SELECT * FROM partnerships ORDER BY created_at DESC LIMIT 500")); });
app.MapGet("/api/admin/contacts", (HttpContext ctx) => { var g = RequireAdmin(ctx, dbPath, out _); if (g != null) return g; return Ok(Query(dbPath, "SELECT * FROM contact_messages ORDER BY created_at DESC LIMIT 500")); });
app.MapGet("/api/admin/newsletter", (HttpContext ctx) => { var g = RequireAdmin(ctx, dbPath, out _); if (g != null) return g; return Ok(Query(dbPath, "SELECT * FROM newsletter_subscribers ORDER BY created_at DESC LIMIT 1000")); });
app.MapGet("/api/admin/orders", (HttpContext ctx) => {
    var g = RequireAdmin(ctx, dbPath, out _); if (g != null) return g;
    var orders = Query(dbPath, "SELECT * FROM orders ORDER BY created_at DESC LIMIT 500");
    foreach (var o in orders) { var id = Convert.ToInt32(o["id"]); o["items"] = Query(dbPath, "SELECT * FROM order_items WHERE order_id=$id", c => c.Parameters.AddWithValue("$id", id)); }
    return Ok(orders);
});
app.MapGet("/api/admin/audit", (HttpContext ctx) => { var g = RequireAdmin(ctx, dbPath, out _); if (g != null) return g; return Ok(Query(dbPath, "SELECT a.*, u.name as user_name, u.email as user_email FROM audit_logs a LEFT JOIN users u ON u.id=a.user_id ORDER BY a.created_at DESC LIMIT 300")); });
app.MapGet("/api/admin/programs", (HttpContext ctx) => { var g = RequireAdmin(ctx, dbPath, out _); if (g != null) return g; return Ok(Query(dbPath, "SELECT * FROM programs ORDER BY sort_order,id")); });
app.MapGet("/api/admin/projects", (HttpContext ctx) => { var g = RequireAdmin(ctx, dbPath, out _); if (g != null) return g; return Ok(Query(dbPath, "SELECT * FROM projects ORDER BY created_at DESC")); });
app.MapGet("/api/admin/events", (HttpContext ctx) => { var g = RequireAdmin(ctx, dbPath, out _); if (g != null) return g; return Ok(Query(dbPath, "SELECT * FROM events ORDER BY created_at DESC")); });
app.MapGet("/api/admin/news", (HttpContext ctx) => { var g = RequireAdmin(ctx, dbPath, out _); if (g != null) return g; return Ok(Query(dbPath, "SELECT * FROM news ORDER BY created_at DESC")); });
app.MapGet("/api/admin/stories", (HttpContext ctx) => { var g = RequireAdmin(ctx, dbPath, out _); if (g != null) return g; return Ok(Query(dbPath, "SELECT * FROM stories ORDER BY created_at DESC")); });
app.MapGet("/api/admin/media", (HttpContext ctx) => { var g = RequireAdmin(ctx, dbPath, out _); if (g != null) return g; return Ok(Query(dbPath, "SELECT * FROM media ORDER BY created_at DESC")); });
app.MapGet("/api/admin/products", (HttpContext ctx) => { var g = RequireAdmin(ctx, dbPath, out _); if (g != null) return g; return Ok(Query(dbPath, "SELECT * FROM products ORDER BY id")); });
app.MapGet("/api/admin/impact", (HttpContext ctx) => { var g = RequireAdmin(ctx, dbPath, out _); if (g != null) return g; return Ok(Query(dbPath, "SELECT * FROM impact_stats ORDER BY sort_order,id")); });
app.MapGet("/api/admin/leadership", (HttpContext ctx) => { var g = RequireAdmin(ctx, dbPath, out _); if (g != null) return g; return Ok(Query(dbPath, "SELECT * FROM leadership ORDER BY sort_order,id")); });
app.MapGet("/api/admin/reports", (HttpContext ctx) => { var g = RequireAdmin(ctx, dbPath, out _); if (g != null) return g; return Ok(Query(dbPath, "SELECT * FROM reports ORDER BY created_at DESC")); });
app.MapGet("/api/admin/settings", (HttpContext ctx) => { var g = RequireAdmin(ctx, dbPath, out _); if (g != null) return g; return Ok(Query(dbPath, "SELECT key,value,updated_at FROM site_settings ORDER BY key")); });
app.MapGet("/api/admin/users", (HttpContext ctx) => { var g = RequireAdmin(ctx, dbPath, out _); if (g != null) return g; return Ok(Query(dbPath, "SELECT id,name,email,role,is_active,created_at FROM users ORDER BY id")); });

// ---------- ADMIN: MUTATIONS ----------
static async Task<Dictionary<string, object?>> Body(HttpContext ctx) => await JsonSerializer.DeserializeAsync<Dictionary<string, object?>>(ctx.Request.Body, J()) ?? new();
static string S(Dictionary<string, object?> b, string k, int max=4000) => Security.Clean(b.GetValueOrDefault(k)?.ToString(), max);
static int I(Dictionary<string, object?> b, string k) => int.TryParse(b.GetValueOrDefault(k)?.ToString(), out var v) ? v : 0;
static double D(Dictionary<string, object?> b, string k) => double.TryParse(b.GetValueOrDefault(k)?.ToString(), out var v) ? v : 0;

app.MapPost("/api/admin/settings", async (HttpContext ctx) => {
    var g = RequireAdminPost(ctx, dbPath, out var user); if (g != null) return g;
    var b = await Body(ctx);
    foreach (var kv in b) {
        var key = Security.Clean(kv.Key, 80);
        var val = Security.Clean(kv.Value?.ToString(), 4000);
        if (string.IsNullOrWhiteSpace(key)) continue;
        Exec(dbPath, "INSERT INTO site_settings(key,value,updated_at) VALUES($k,$v,datetime('now')) ON CONFLICT(key) DO UPDATE SET value=$v, updated_at=datetime('now')",
            c => { c.Parameters.AddWithValue("$k", key); c.Parameters.AddWithValue("$v", val); });
    }
    Audit(dbPath, user!.Id, "settings.update", "site_settings", "", "Settings updated", ctx.Connection.RemoteIpAddress?.ToString() ?? "");
    return Ok(new { message = "Settings saved." });
});

// Programs
app.MapPost("/api/admin/programs", async (HttpContext ctx) => {
    var g = RequireAdminPost(ctx, dbPath, out var user); if (g != null) return g; var b = await Body(ctx);
    Exec(dbPath, @"INSERT INTO programs(slug,title_en,title_sw,summary_en,summary_sw,description_en,description_sw,objectives_en,objectives_sw,target_en,target_sw,activities_en,activities_sw,image_url,status,sort_order)
        VALUES($slug,$te,$ts,$se,$ss,$de,$ds,$oe,$os,$tae,$tas,$ae,$as,$img,$st,$so)",
        c => { c.Parameters.AddWithValue("$slug", S(b,"slug",120)); c.Parameters.AddWithValue("$te",S(b,"title_en",200)); c.Parameters.AddWithValue("$ts",S(b,"title_sw",200));
            c.Parameters.AddWithValue("$se",S(b,"summary_en")); c.Parameters.AddWithValue("$ss",S(b,"summary_sw")); c.Parameters.AddWithValue("$de",S(b,"description_en")); c.Parameters.AddWithValue("$ds",S(b,"description_sw"));
            c.Parameters.AddWithValue("$oe",S(b,"objectives_en")); c.Parameters.AddWithValue("$os",S(b,"objectives_sw")); c.Parameters.AddWithValue("$tae",S(b,"target_en")); c.Parameters.AddWithValue("$tas",S(b,"target_sw"));
            c.Parameters.AddWithValue("$ae",S(b,"activities_en")); c.Parameters.AddWithValue("$as",S(b,"activities_sw")); c.Parameters.AddWithValue("$img",S(b,"image_url",500)); c.Parameters.AddWithValue("$st",S(b,"status",30)); c.Parameters.AddWithValue("$so",I(b,"sort_order")); });
    Audit(dbPath, user!.Id, "program.create", "program", "", S(b,"title_en",200), ctx.Connection.RemoteIpAddress?.ToString() ?? "");
    return Ok(new { message = "Program created." });
});
app.MapPut("/api/admin/programs/{id:int}", async (HttpContext ctx, int id) => {
    var g = RequireAdminPost(ctx, dbPath, out var user); if (g != null) return g; var b = await Body(ctx);
    Exec(dbPath, @"UPDATE programs SET slug=$slug,title_en=$te,title_sw=$ts,summary_en=$se,summary_sw=$ss,description_en=$de,description_sw=$ds,objectives_en=$oe,objectives_sw=$os,target_en=$tae,target_sw=$tas,activities_en=$ae,activities_sw=$as,image_url=$img,status=$st,sort_order=$so,updated_at=datetime('now') WHERE id=$id",
        c => { c.Parameters.AddWithValue("$id",id); c.Parameters.AddWithValue("$slug", S(b,"slug",120)); c.Parameters.AddWithValue("$te",S(b,"title_en",200)); c.Parameters.AddWithValue("$ts",S(b,"title_sw",200));
            c.Parameters.AddWithValue("$se",S(b,"summary_en")); c.Parameters.AddWithValue("$ss",S(b,"summary_sw")); c.Parameters.AddWithValue("$de",S(b,"description_en")); c.Parameters.AddWithValue("$ds",S(b,"description_sw"));
            c.Parameters.AddWithValue("$oe",S(b,"objectives_en")); c.Parameters.AddWithValue("$os",S(b,"objectives_sw")); c.Parameters.AddWithValue("$tae",S(b,"target_en")); c.Parameters.AddWithValue("$tas",S(b,"target_sw"));
            c.Parameters.AddWithValue("$ae",S(b,"activities_en")); c.Parameters.AddWithValue("$as",S(b,"activities_sw")); c.Parameters.AddWithValue("$img",S(b,"image_url",500)); c.Parameters.AddWithValue("$st",S(b,"status",30)); c.Parameters.AddWithValue("$so",I(b,"sort_order")); });
    Audit(dbPath, user!.Id, "program.update", "program", id.ToString(), S(b,"title_en",200), ctx.Connection.RemoteIpAddress?.ToString() ?? "");
    return Ok(new { message = "Program updated." });
});
app.MapDelete("/api/admin/programs/{id:int}", (HttpContext ctx, int id) => {
    var g = RequireAdminPost(ctx, dbPath, out var user); if (g != null) return g;
    Exec(dbPath, "DELETE FROM programs WHERE id=$id", c => c.Parameters.AddWithValue("$id", id));
    Audit(dbPath, user!.Id, "program.delete", "program", id.ToString(), "", ctx.Connection.RemoteIpAddress?.ToString() ?? ""); return Ok(new { message="Deleted." });
});

// Projects
app.MapPost("/api/admin/projects", async (HttpContext ctx) => {
    var g = RequireAdminPost(ctx, dbPath, out var user); if (g != null) return g; var b = await Body(ctx);
    Exec(dbPath, @"INSERT INTO projects(title_en,title_sw,summary_en,summary_sw,description_en,description_sw,category,status,location,start_date,end_date,budget_amount,budget_currency,budget_public,outcomes_en,outcomes_sw,image_url,report_url)
        VALUES($te,$ts,$se,$ss,$de,$ds,$cat,$st,$loc,$sd,$ed,$ba,$bc,$bp,$oe,$os,$img,$rep)",
        c => { c.Parameters.AddWithValue("$te",S(b,"title_en",200)); c.Parameters.AddWithValue("$ts",S(b,"title_sw",200)); c.Parameters.AddWithValue("$se",S(b,"summary_en")); c.Parameters.AddWithValue("$ss",S(b,"summary_sw"));
            c.Parameters.AddWithValue("$de",S(b,"description_en")); c.Parameters.AddWithValue("$ds",S(b,"description_sw")); c.Parameters.AddWithValue("$cat",S(b,"category",60)); c.Parameters.AddWithValue("$st",S(b,"status",30));
            c.Parameters.AddWithValue("$loc",S(b,"location",160)); c.Parameters.AddWithValue("$sd",(object?)NullIfEmpty(S(b,"start_date",30)) ?? DBNull.Value); c.Parameters.AddWithValue("$ed",(object?)NullIfEmpty(S(b,"end_date",30)) ?? DBNull.Value);
            c.Parameters.AddWithValue("$ba", b.GetValueOrDefault("budget_amount") is null || S(b,"budget_amount",30)=="" ? DBNull.Value : D(b,"budget_amount")); c.Parameters.AddWithValue("$bc",S(b,"budget_currency",10)==""?"TZS":S(b,"budget_currency",10));
            c.Parameters.AddWithValue("$bp", I(b,"budget_public")); c.Parameters.AddWithValue("$oe",S(b,"outcomes_en")); c.Parameters.AddWithValue("$os",S(b,"outcomes_sw")); c.Parameters.AddWithValue("$img",S(b,"image_url",500)); c.Parameters.AddWithValue("$rep",S(b,"report_url",500)); });
    Audit(dbPath, user!.Id, "project.create", "project", "", S(b,"title_en",200), ctx.Connection.RemoteIpAddress?.ToString() ?? "");
    return Ok(new { message = "Project created." });
});
app.MapPut("/api/admin/projects/{id:int}", async (HttpContext ctx, int id) => {
    var g = RequireAdminPost(ctx, dbPath, out var user); if (g != null) return g; var b = await Body(ctx);
    Exec(dbPath, @"UPDATE projects SET title_en=$te,title_sw=$ts,summary_en=$se,summary_sw=$ss,description_en=$de,description_sw=$ds,category=$cat,status=$st,location=$loc,start_date=$sd,end_date=$ed,budget_amount=$ba,budget_currency=$bc,budget_public=$bp,outcomes_en=$oe,outcomes_sw=$os,image_url=$img,report_url=$rep,updated_at=datetime('now') WHERE id=$id",
        c => { c.Parameters.AddWithValue("$id",id); c.Parameters.AddWithValue("$te",S(b,"title_en",200)); c.Parameters.AddWithValue("$ts",S(b,"title_sw",200)); c.Parameters.AddWithValue("$se",S(b,"summary_en")); c.Parameters.AddWithValue("$ss",S(b,"summary_sw"));
            c.Parameters.AddWithValue("$de",S(b,"description_en")); c.Parameters.AddWithValue("$ds",S(b,"description_sw")); c.Parameters.AddWithValue("$cat",S(b,"category",60)); c.Parameters.AddWithValue("$st",S(b,"status",30));
            c.Parameters.AddWithValue("$loc",S(b,"location",160)); c.Parameters.AddWithValue("$sd",(object?)NullIfEmpty(S(b,"start_date",30)) ?? DBNull.Value); c.Parameters.AddWithValue("$ed",(object?)NullIfEmpty(S(b,"end_date",30)) ?? DBNull.Value);
            c.Parameters.AddWithValue("$ba", S(b,"budget_amount",30)=="" ? DBNull.Value : D(b,"budget_amount")); c.Parameters.AddWithValue("$bc",S(b,"budget_currency",10)==""?"TZS":S(b,"budget_currency",10));
            c.Parameters.AddWithValue("$bp", I(b,"budget_public")); c.Parameters.AddWithValue("$oe",S(b,"outcomes_en")); c.Parameters.AddWithValue("$os",S(b,"outcomes_sw")); c.Parameters.AddWithValue("$img",S(b,"image_url",500)); c.Parameters.AddWithValue("$rep",S(b,"report_url",500)); });
    Audit(dbPath, user!.Id, "project.update", "project", id.ToString(), S(b,"title_en",200), ctx.Connection.RemoteIpAddress?.ToString() ?? "");
    return Ok(new { message = "Project updated." });
});
app.MapDelete("/api/admin/projects/{id:int}", (HttpContext ctx, int id) => { var g = RequireAdminPost(ctx, dbPath, out var user); if (g != null) return g; Exec(dbPath, "DELETE FROM projects WHERE id=$id", c => c.Parameters.AddWithValue("$id", id)); Audit(dbPath, user!.Id, "project.delete", "project", id.ToString(), "", ctx.Connection.RemoteIpAddress?.ToString() ?? ""); return Ok(new { message="Deleted." }); });

static string? NullIfEmpty(string s) => string.IsNullOrWhiteSpace(s) ? null : s;

// Events
app.MapPost("/api/admin/events", async (HttpContext ctx) => { var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; var b=await Body(ctx);
    Exec(dbPath, @"INSERT INTO events(title_en,title_sw,description_en,description_sw,category,location,event_date,end_date,capacity,status,image_url) VALUES($te,$ts,$de,$ds,$cat,$loc,$sd,$ed,$cap,$st,$img)",
        c=>{ c.Parameters.AddWithValue("$te",S(b,"title_en",200)); c.Parameters.AddWithValue("$ts",S(b,"title_sw",200)); c.Parameters.AddWithValue("$de",S(b,"description_en")); c.Parameters.AddWithValue("$ds",S(b,"description_sw"));
            c.Parameters.AddWithValue("$cat",S(b,"category",60)); c.Parameters.AddWithValue("$loc",S(b,"location",160)); c.Parameters.AddWithValue("$sd",(object?)NullIfEmpty(S(b,"event_date",30)) ?? DBNull.Value); c.Parameters.AddWithValue("$ed",(object?)NullIfEmpty(S(b,"end_date",30)) ?? DBNull.Value);
            c.Parameters.AddWithValue("$cap", S(b,"capacity",20)==""?DBNull.Value:I(b,"capacity")); c.Parameters.AddWithValue("$st",S(b,"status",30)==""?"upcoming":S(b,"status",30)); c.Parameters.AddWithValue("$img",S(b,"image_url",500)); });
    Audit(dbPath,user!.Id,"event.create","event","",S(b,"title_en",200),ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Event created."}); });
app.MapPut("/api/admin/events/{id:int}", async (HttpContext ctx,int id) => { var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; var b=await Body(ctx);
    Exec(dbPath, @"UPDATE events SET title_en=$te,title_sw=$ts,description_en=$de,description_sw=$ds,category=$cat,location=$loc,event_date=$sd,end_date=$ed,capacity=$cap,status=$st,image_url=$img WHERE id=$id",
        c=>{ c.Parameters.AddWithValue("$id",id); c.Parameters.AddWithValue("$te",S(b,"title_en",200)); c.Parameters.AddWithValue("$ts",S(b,"title_sw",200)); c.Parameters.AddWithValue("$de",S(b,"description_en")); c.Parameters.AddWithValue("$ds",S(b,"description_sw"));
            c.Parameters.AddWithValue("$cat",S(b,"category",60)); c.Parameters.AddWithValue("$loc",S(b,"location",160)); c.Parameters.AddWithValue("$sd",(object?)NullIfEmpty(S(b,"event_date",30)) ?? DBNull.Value); c.Parameters.AddWithValue("$ed",(object?)NullIfEmpty(S(b,"end_date",30)) ?? DBNull.Value);
            c.Parameters.AddWithValue("$cap", S(b,"capacity",20)==""?DBNull.Value:I(b,"capacity")); c.Parameters.AddWithValue("$st",S(b,"status",30)); c.Parameters.AddWithValue("$img",S(b,"image_url",500)); });
    Audit(dbPath,user!.Id,"event.update","event",id.ToString(),S(b,"title_en",200),ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Event updated."}); });
app.MapDelete("/api/admin/events/{id:int}", (HttpContext ctx,int id)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; Exec(dbPath,"DELETE FROM events WHERE id=$id",c=>c.Parameters.AddWithValue("$id",id)); Audit(dbPath,user!.Id,"event.delete","event",id.ToString(),"",ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Deleted."}); });
app.MapGet("/api/admin/events/{id:int}/registrations", (HttpContext ctx,int id)=>{ var g=RequireAdmin(ctx,dbPath,out _); if(g!=null) return g; return Ok(Query(dbPath,"SELECT * FROM event_registrations WHERE event_id=$id ORDER BY created_at DESC", c=>c.Parameters.AddWithValue("$id",id))); });

// News
app.MapPost("/api/admin/news", async (HttpContext ctx)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; var b=await Body(ctx);
    Exec(dbPath, @"INSERT INTO news(title_en,title_sw,summary_en,summary_sw,body_en,body_sw,category,image_url,status,published_at) VALUES($te,$ts,$se,$ss,$be,$bs,$cat,$img,$st,$pa)",
        c=>{ c.Parameters.AddWithValue("$te",S(b,"title_en",200)); c.Parameters.AddWithValue("$ts",S(b,"title_sw",200)); c.Parameters.AddWithValue("$se",S(b,"summary_en")); c.Parameters.AddWithValue("$ss",S(b,"summary_sw")); c.Parameters.AddWithValue("$be",S(b,"body_en")); c.Parameters.AddWithValue("$bs",S(b,"body_sw"));
            c.Parameters.AddWithValue("$cat",S(b,"category",60)); c.Parameters.AddWithValue("$img",S(b,"image_url",500)); c.Parameters.AddWithValue("$st",S(b,"status",30)==""?"published":S(b,"status",30)); c.Parameters.AddWithValue("$pa",(object?)NullIfEmpty(S(b,"published_at",30)) ?? DateTime.UtcNow.ToString("yyyy-MM-dd")); });
    Audit(dbPath,user!.Id,"news.create","news","",S(b,"title_en",200),ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="News created."}); });
app.MapPut("/api/admin/news/{id:int}", async (HttpContext ctx,int id)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; var b=await Body(ctx);
    Exec(dbPath, @"UPDATE news SET title_en=$te,title_sw=$ts,summary_en=$se,summary_sw=$ss,body_en=$be,body_sw=$bs,category=$cat,image_url=$img,status=$st,published_at=$pa WHERE id=$id",
        c=>{ c.Parameters.AddWithValue("$id",id); c.Parameters.AddWithValue("$te",S(b,"title_en",200)); c.Parameters.AddWithValue("$ts",S(b,"title_sw",200)); c.Parameters.AddWithValue("$se",S(b,"summary_en")); c.Parameters.AddWithValue("$ss",S(b,"summary_sw")); c.Parameters.AddWithValue("$be",S(b,"body_en")); c.Parameters.AddWithValue("$bs",S(b,"body_sw"));
            c.Parameters.AddWithValue("$cat",S(b,"category",60)); c.Parameters.AddWithValue("$img",S(b,"image_url",500)); c.Parameters.AddWithValue("$st",S(b,"status",30)); c.Parameters.AddWithValue("$pa",(object?)NullIfEmpty(S(b,"published_at",30)) ?? DBNull.Value); });
    Audit(dbPath,user!.Id,"news.update","news",id.ToString(),S(b,"title_en",200),ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="News updated."}); });
app.MapDelete("/api/admin/news/{id:int}", (HttpContext ctx,int id)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; Exec(dbPath,"DELETE FROM news WHERE id=$id",c=>c.Parameters.AddWithValue("$id",id)); Audit(dbPath,user!.Id,"news.delete","news",id.ToString(),"",ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Deleted."}); });

// Products
app.MapPost("/api/admin/products", async (HttpContext ctx)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; var b=await Body(ctx);
    Exec(dbPath, @"INSERT INTO products(name_en,name_sw,description_en,description_sw,price,currency,image_url,category,availability) VALUES($ne,$ns,$de,$ds,$p,$cur,$img,$cat,$av)",
        c=>{ c.Parameters.AddWithValue("$ne",S(b,"name_en",160)); c.Parameters.AddWithValue("$ns",S(b,"name_sw",160)); c.Parameters.AddWithValue("$de",S(b,"description_en")); c.Parameters.AddWithValue("$ds",S(b,"description_sw")); c.Parameters.AddWithValue("$p",D(b,"price")); c.Parameters.AddWithValue("$cur",S(b,"currency",10)==""?"TZS":S(b,"currency",10)); c.Parameters.AddWithValue("$img",S(b,"image_url",500)); c.Parameters.AddWithValue("$cat",S(b,"category",60)); c.Parameters.AddWithValue("$av",S(b,"availability",30)==""?"in_stock":S(b,"availability",30)); });
    Audit(dbPath,user!.Id,"product.create","product","",S(b,"name_en",160),ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Product created."}); });
app.MapPut("/api/admin/products/{id:int}", async (HttpContext ctx,int id)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; var b=await Body(ctx);
    Exec(dbPath, @"UPDATE products SET name_en=$ne,name_sw=$ns,description_en=$de,description_sw=$ds,price=$p,currency=$cur,image_url=$img,category=$cat,availability=$av WHERE id=$id",
        c=>{ c.Parameters.AddWithValue("$id",id); c.Parameters.AddWithValue("$ne",S(b,"name_en",160)); c.Parameters.AddWithValue("$ns",S(b,"name_sw",160)); c.Parameters.AddWithValue("$de",S(b,"description_en")); c.Parameters.AddWithValue("$ds",S(b,"description_sw")); c.Parameters.AddWithValue("$p",D(b,"price")); c.Parameters.AddWithValue("$cur",S(b,"currency",10)==""?"TZS":S(b,"currency",10)); c.Parameters.AddWithValue("$img",S(b,"image_url",500)); c.Parameters.AddWithValue("$cat",S(b,"category",60)); c.Parameters.AddWithValue("$av",S(b,"availability",30)); });
    Audit(dbPath,user!.Id,"product.update","product",id.ToString(),S(b,"name_en",160),ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Product updated."}); });
app.MapDelete("/api/admin/products/{id:int}", (HttpContext ctx,int id)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; Exec(dbPath,"DELETE FROM products WHERE id=$id",c=>c.Parameters.AddWithValue("$id",id)); Audit(dbPath,user!.Id,"product.delete","product",id.ToString(),"",ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Deleted."}); });

// Status updates
app.MapPost("/api/admin/donations/{id:int}/status", async (HttpContext ctx,int id)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; var b=await Body(ctx); var st=S(b,"status",30);
    Exec(dbPath, "UPDATE donations SET status=$s, verified_by=$u, verified_at=CASE WHEN $s IN ('verified','approved') THEN datetime('now') ELSE verified_at END WHERE id=$id",
        c=>{ c.Parameters.AddWithValue("$s",st); c.Parameters.AddWithValue("$u",user!.Id); c.Parameters.AddWithValue("$id",id); });
    Audit(dbPath,user!.Id,"donation.status","donation",id.ToString(),st,ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Donation updated."}); });
app.MapPost("/api/admin/volunteers/{id:int}/status", async (HttpContext ctx,int id)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; var b=await Body(ctx); var st=S(b,"status",30); var note = b.ContainsKey("admin_note") ? (object)S(b,"admin_note",1000) : DBNull.Value;
    Exec(dbPath,"UPDATE volunteers SET status=$s, admin_note=COALESCE($n, admin_note) WHERE id=$id", c=>{ c.Parameters.AddWithValue("$s",st); c.Parameters.AddWithValue("$n",note); c.Parameters.AddWithValue("$id",id); });
    Audit(dbPath,user!.Id,"volunteer.status","volunteer",id.ToString(),st,ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Volunteer updated."}); });
app.MapPost("/api/admin/partnerships/{id:int}/status", async (HttpContext ctx,int id)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; var b=await Body(ctx); var st=S(b,"status",30); var note = b.ContainsKey("admin_note") ? (object)S(b,"admin_note",1000) : DBNull.Value;
    Exec(dbPath,"UPDATE partnerships SET status=$s, admin_note=COALESCE($n, admin_note) WHERE id=$id", c=>{ c.Parameters.AddWithValue("$s",st); c.Parameters.AddWithValue("$n",note); c.Parameters.AddWithValue("$id",id); });
    Audit(dbPath,user!.Id,"partnership.status","partnership",id.ToString(),st,ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Partnership updated."}); });
app.MapPost("/api/admin/orders/{id:int}/status", async (HttpContext ctx,int id)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; var b=await Body(ctx); var st=S(b,"status",30);
    Exec(dbPath,"UPDATE orders SET status=$s WHERE id=$id", c=>{ c.Parameters.AddWithValue("$s",st); c.Parameters.AddWithValue("$id",id); });
    Audit(dbPath,user!.Id,"order.status","order",id.ToString(),st,ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Order updated."}); });
app.MapPost("/api/admin/contacts/{id:int}/status", async (HttpContext ctx,int id)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; var b=await Body(ctx); var st=S(b,"status",30);
    Exec(dbPath,"UPDATE contact_messages SET status=$s WHERE id=$id", c=>{ c.Parameters.AddWithValue("$s",st); c.Parameters.AddWithValue("$id",id); }); return Ok(new{message="Updated."}); });

// Impact
app.MapPost("/api/admin/impact", async (HttpContext ctx)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; var b=await Body(ctx);
    Exec(dbPath, @"INSERT INTO impact_stats(label_en,label_sw,value,suffix,period,source,verification_status,public_visible,sort_order) VALUES($le,$ls,$v,$suf,$per,$src,$ver,$pub,$so)",
        c=>{ c.Parameters.AddWithValue("$le",S(b,"label_en",160)); c.Parameters.AddWithValue("$ls",S(b,"label_sw",160)); c.Parameters.AddWithValue("$v",D(b,"value")); c.Parameters.AddWithValue("$suf",S(b,"suffix",20)); c.Parameters.AddWithValue("$per",S(b,"period",60)); c.Parameters.AddWithValue("$src",S(b,"source",200)); c.Parameters.AddWithValue("$ver",S(b,"verification_status",30)==""?"pending":S(b,"verification_status",30)); c.Parameters.AddWithValue("$pub",I(b,"public_visible")); c.Parameters.AddWithValue("$so",I(b,"sort_order")); });
    Audit(dbPath,user!.Id,"impact.create","impact","",S(b,"label_en",160),ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Impact stat created."}); });
app.MapPut("/api/admin/impact/{id:int}", async (HttpContext ctx,int id)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; var b=await Body(ctx);
    Exec(dbPath, @"UPDATE impact_stats SET label_en=$le,label_sw=$ls,value=$v,suffix=$suf,period=$per,source=$src,verification_status=$ver,public_visible=$pub,sort_order=$so,updated_at=datetime('now') WHERE id=$id",
        c=>{ c.Parameters.AddWithValue("$id",id); c.Parameters.AddWithValue("$le",S(b,"label_en",160)); c.Parameters.AddWithValue("$ls",S(b,"label_sw",160)); c.Parameters.AddWithValue("$v",D(b,"value")); c.Parameters.AddWithValue("$suf",S(b,"suffix",20)); c.Parameters.AddWithValue("$per",S(b,"period",60)); c.Parameters.AddWithValue("$src",S(b,"source",200)); c.Parameters.AddWithValue("$ver",S(b,"verification_status",30)); c.Parameters.AddWithValue("$pub",I(b,"public_visible")); c.Parameters.AddWithValue("$so",I(b,"sort_order")); });
    Audit(dbPath,user!.Id,"impact.update","impact",id.ToString(),S(b,"label_en",160),ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Impact stat updated."}); });
app.MapDelete("/api/admin/impact/{id:int}", (HttpContext ctx,int id)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; Exec(dbPath,"DELETE FROM impact_stats WHERE id=$id",c=>c.Parameters.AddWithValue("$id",id)); return Ok(new{message="Deleted."}); });

// Leadership
app.MapPost("/api/admin/leadership", async (HttpContext ctx)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; var b=await Body(ctx);
    Exec(dbPath, @"INSERT INTO leadership(full_name,position_en,position_sw,bio_en,bio_sw,responsibilities_en,responsibilities_sw,image_url,sort_order,public_visible) VALUES($n,$pe,$ps,$be,$bs,$re,$rs,$img,$so,$pub)",
        c=>{ c.Parameters.AddWithValue("$n",S(b,"full_name",160)); c.Parameters.AddWithValue("$pe",S(b,"position_en",160)); c.Parameters.AddWithValue("$ps",S(b,"position_sw",160)); c.Parameters.AddWithValue("$be",S(b,"bio_en")); c.Parameters.AddWithValue("$bs",S(b,"bio_sw")); c.Parameters.AddWithValue("$re",S(b,"responsibilities_en")); c.Parameters.AddWithValue("$rs",S(b,"responsibilities_sw")); c.Parameters.AddWithValue("$img",S(b,"image_url",500)); c.Parameters.AddWithValue("$so",I(b,"sort_order")); c.Parameters.AddWithValue("$pub", b.ContainsKey("public_visible") ? I(b,"public_visible") : 1); });
    Audit(dbPath,user!.Id,"leadership.create","leadership","",S(b,"full_name",160),ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Leader added."}); });
app.MapPut("/api/admin/leadership/{id:int}", async (HttpContext ctx,int id)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; var b=await Body(ctx);
    Exec(dbPath, @"UPDATE leadership SET full_name=$n,position_en=$pe,position_sw=$ps,bio_en=$be,bio_sw=$bs,responsibilities_en=$re,responsibilities_sw=$rs,image_url=$img,sort_order=$so,public_visible=$pub WHERE id=$id",
        c=>{ c.Parameters.AddWithValue("$id",id); c.Parameters.AddWithValue("$n",S(b,"full_name",160)); c.Parameters.AddWithValue("$pe",S(b,"position_en",160)); c.Parameters.AddWithValue("$ps",S(b,"position_sw",160)); c.Parameters.AddWithValue("$be",S(b,"bio_en")); c.Parameters.AddWithValue("$bs",S(b,"bio_sw")); c.Parameters.AddWithValue("$re",S(b,"responsibilities_en")); c.Parameters.AddWithValue("$rs",S(b,"responsibilities_sw")); c.Parameters.AddWithValue("$img",S(b,"image_url",500)); c.Parameters.AddWithValue("$so",I(b,"sort_order")); c.Parameters.AddWithValue("$pub",I(b,"public_visible")); });
    Audit(dbPath,user!.Id,"leadership.update","leadership",id.ToString(),S(b,"full_name",160),ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Leader updated."}); });
app.MapDelete("/api/admin/leadership/{id:int}", (HttpContext ctx,int id)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; Exec(dbPath,"DELETE FROM leadership WHERE id=$id",c=>c.Parameters.AddWithValue("$id",id)); return Ok(new{message="Deleted."}); });

// Reports
app.MapPost("/api/admin/reports", async (HttpContext ctx)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; var b=await Body(ctx);
    Exec(dbPath, @"INSERT INTO reports(title_en,title_sw,category,period,file_url,summary_en,summary_sw,public_visible,published_at) VALUES($te,$ts,$cat,$per,$url,$se,$ss,$pub,$pa)",
        c=>{ c.Parameters.AddWithValue("$te",S(b,"title_en",200)); c.Parameters.AddWithValue("$ts",S(b,"title_sw",200)); c.Parameters.AddWithValue("$cat",S(b,"category",60)); c.Parameters.AddWithValue("$per",S(b,"period",60)); c.Parameters.AddWithValue("$url",S(b,"file_url",500)); c.Parameters.AddWithValue("$se",S(b,"summary_en")); c.Parameters.AddWithValue("$ss",S(b,"summary_sw")); c.Parameters.AddWithValue("$pub",I(b,"public_visible")); c.Parameters.AddWithValue("$pa",(object?)NullIfEmpty(S(b,"published_at",30)) ?? DBNull.Value); });
    Audit(dbPath,user!.Id,"report.create","report","",S(b,"title_en",200),ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Report saved."}); });
app.MapPut("/api/admin/reports/{id:int}", async (HttpContext ctx,int id)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; var b=await Body(ctx);
    Exec(dbPath, @"UPDATE reports SET title_en=$te,title_sw=$ts,category=$cat,period=$per,file_url=$url,summary_en=$se,summary_sw=$ss,public_visible=$pub,published_at=$pa WHERE id=$id",
        c=>{ c.Parameters.AddWithValue("$id",id); c.Parameters.AddWithValue("$te",S(b,"title_en",200)); c.Parameters.AddWithValue("$ts",S(b,"title_sw",200)); c.Parameters.AddWithValue("$cat",S(b,"category",60)); c.Parameters.AddWithValue("$per",S(b,"period",60)); c.Parameters.AddWithValue("$url",S(b,"file_url",500)); c.Parameters.AddWithValue("$se",S(b,"summary_en")); c.Parameters.AddWithValue("$ss",S(b,"summary_sw")); c.Parameters.AddWithValue("$pub",I(b,"public_visible")); c.Parameters.AddWithValue("$pa",(object?)NullIfEmpty(S(b,"published_at",30)) ?? DBNull.Value); });
    Audit(dbPath,user!.Id,"report.update","report",id.ToString(),S(b,"title_en",200),ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Report updated."}); });
app.MapDelete("/api/admin/reports/{id:int}", (HttpContext ctx,int id)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; Exec(dbPath,"DELETE FROM reports WHERE id=$id",c=>c.Parameters.AddWithValue("$id",id)); return Ok(new{message="Deleted."}); });

// Media
app.MapPost("/api/admin/media", async (HttpContext ctx)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; var b=await Body(ctx);
    Exec(dbPath, @"INSERT INTO media(kind,title_en,title_sw,caption_en,caption_sw,url,thumbnail_url,category,consent_confirmed,public_visible) VALUES($k,$te,$ts,$ce,$cs,$url,$th,$cat,$con,$pub)",
        c=>{ c.Parameters.AddWithValue("$k",S(b,"kind",20)==""?"photo":S(b,"kind",20)); c.Parameters.AddWithValue("$te",S(b,"title_en",200)); c.Parameters.AddWithValue("$ts",S(b,"title_sw",200)); c.Parameters.AddWithValue("$ce",S(b,"caption_en")); c.Parameters.AddWithValue("$cs",S(b,"caption_sw")); c.Parameters.AddWithValue("$url",S(b,"url",1000)); c.Parameters.AddWithValue("$th",S(b,"thumbnail_url",1000)); c.Parameters.AddWithValue("$cat",S(b,"category",60)); c.Parameters.AddWithValue("$con",I(b,"consent_confirmed")); c.Parameters.AddWithValue("$pub",I(b,"public_visible")); });
    Audit(dbPath,user!.Id,"media.create","media","",S(b,"title_en",200),ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Media saved."}); });
app.MapPut("/api/admin/media/{id:int}", async (HttpContext ctx,int id)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; var b=await Body(ctx);
    Exec(dbPath, @"UPDATE media SET kind=$k,title_en=$te,title_sw=$ts,caption_en=$ce,caption_sw=$cs,url=$url,thumbnail_url=$th,category=$cat,consent_confirmed=$con,public_visible=$pub WHERE id=$id",
        c=>{ c.Parameters.AddWithValue("$id",id); c.Parameters.AddWithValue("$k",S(b,"kind",20)==""?"photo":S(b,"kind",20)); c.Parameters.AddWithValue("$te",S(b,"title_en",200)); c.Parameters.AddWithValue("$ts",S(b,"title_sw",200)); c.Parameters.AddWithValue("$ce",S(b,"caption_en")); c.Parameters.AddWithValue("$cs",S(b,"caption_sw")); c.Parameters.AddWithValue("$url",S(b,"url",1000)); c.Parameters.AddWithValue("$th",S(b,"thumbnail_url",1000)); c.Parameters.AddWithValue("$cat",S(b,"category",60)); c.Parameters.AddWithValue("$con",I(b,"consent_confirmed")); c.Parameters.AddWithValue("$pub",I(b,"public_visible")); });
    Audit(dbPath,user!.Id,"media.update","media",id.ToString(),S(b,"title_en",200),ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Media updated."}); });
app.MapDelete("/api/admin/media/{id:int}", (HttpContext ctx,int id)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; Exec(dbPath,"DELETE FROM media WHERE id=$id",c=>c.Parameters.AddWithValue("$id",id)); Audit(dbPath,user!.Id,"media.delete","media",id.ToString(),"",ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Deleted."}); });

// Stories
app.MapPost("/api/admin/stories", async (HttpContext ctx)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; var b=await Body(ctx);
    Exec(dbPath, @"INSERT INTO stories(title_en,title_sw,body_en,body_sw,image_url,consent_confirmed,safeguarding_reviewed,status,published_at) VALUES($te,$ts,$be,$bs,$img,$c,$s,$st,$pa)",
        c=>{ c.Parameters.AddWithValue("$te",S(b,"title_en",200)); c.Parameters.AddWithValue("$ts",S(b,"title_sw",200)); c.Parameters.AddWithValue("$be",S(b,"body_en")); c.Parameters.AddWithValue("$bs",S(b,"body_sw")); c.Parameters.AddWithValue("$img",S(b,"image_url",500)); c.Parameters.AddWithValue("$c",I(b,"consent_confirmed")); c.Parameters.AddWithValue("$s",I(b,"safeguarding_reviewed")); c.Parameters.AddWithValue("$st",S(b,"status",30)==""?"draft":S(b,"status",30)); c.Parameters.AddWithValue("$pa",(object?)NullIfEmpty(S(b,"published_at",30)) ?? DBNull.Value); });
    Audit(dbPath,user!.Id,"story.create","story","",S(b,"title_en",200),ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Story saved."}); });
app.MapPut("/api/admin/stories/{id:int}", async (HttpContext ctx,int id)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; var b=await Body(ctx);
    Exec(dbPath, @"UPDATE stories SET title_en=$te,title_sw=$ts,body_en=$be,body_sw=$bs,image_url=$img,consent_confirmed=$c,safeguarding_reviewed=$s,status=$st,published_at=$pa WHERE id=$id",
        c=>{ c.Parameters.AddWithValue("$id",id); c.Parameters.AddWithValue("$te",S(b,"title_en",200)); c.Parameters.AddWithValue("$ts",S(b,"title_sw",200)); c.Parameters.AddWithValue("$be",S(b,"body_en")); c.Parameters.AddWithValue("$bs",S(b,"body_sw")); c.Parameters.AddWithValue("$img",S(b,"image_url",500)); c.Parameters.AddWithValue("$c",I(b,"consent_confirmed")); c.Parameters.AddWithValue("$s",I(b,"safeguarding_reviewed")); c.Parameters.AddWithValue("$st",S(b,"status",30)); c.Parameters.AddWithValue("$pa",(object?)NullIfEmpty(S(b,"published_at",30)) ?? DBNull.Value); });
    Audit(dbPath,user!.Id,"story.update","story",id.ToString(),S(b,"title_en",200),ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Story updated."}); });
app.MapDelete("/api/admin/stories/{id:int}", (HttpContext ctx,int id)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; Exec(dbPath,"DELETE FROM stories WHERE id=$id",c=>c.Parameters.AddWithValue("$id",id)); Audit(dbPath,user!.Id,"story.delete","story",id.ToString(),"",ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="Deleted."}); });

// Users (founder only for creation)
app.MapPost("/api/admin/users", async (HttpContext ctx)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; if(user!.Role!="founder") return Bad("Only the Founder can create admin accounts.",403);
    var b=await Body(ctx); var name=S(b,"name",120); var email=S(b,"email",120).ToLowerInvariant(); var password=b.GetValueOrDefault("password")?.ToString()??""; var role=S(b,"role",30).ToLowerInvariant();
    if(role!="founder" && role!="chairperson") role="chairperson"; if(name.Length<2) return Bad("Name required."); if(!Security.IsEmail(email)) return Bad("Valid email required."); if(password.Length<10) return Bad("Password must be at least 10 characters.");
    try { Exec(dbPath,"INSERT INTO users(name,email,password_hash,role) VALUES($n,$e,$p,$r)", c=>{ c.Parameters.AddWithValue("$n",name); c.Parameters.AddWithValue("$e",email); c.Parameters.AddWithValue("$p",Security.HashPassword(password)); c.Parameters.AddWithValue("$r",role); }); }
    catch { return Bad("Could not create user (email may already exist).",409); }
    Audit(dbPath,user.Id,"user.create","user",email,$"Created {role}",ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="User created."}); });
app.MapPost("/api/admin/users/{id:int}/toggle", async (HttpContext ctx,int id)=>{ var g=RequireAdminPost(ctx,dbPath,out var user); if(g!=null) return g; if(user!.Role!="founder") return Bad("Only the Founder can change user status.",403);
    if(id==user.Id) return Bad("You cannot disable your own account."); Exec(dbPath,"UPDATE users SET is_active = CASE WHEN is_active=1 THEN 0 ELSE 1 END, updated_at=datetime('now') WHERE id=$id", c=>c.Parameters.AddWithValue("$id",id));
    Audit(dbPath,user.Id,"user.toggle","user",id.ToString(),"Toggled active",ctx.Connection.RemoteIpAddress?.ToString()??""); return Ok(new{message="User updated."}); });

app.MapGet("/api/admin/event-registrations", (HttpContext ctx)=>{ var g=RequireAdmin(ctx,dbPath,out _); if(g!=null) return g; return Ok(Query(dbPath, @"SELECT er.*, e.title_en as event_title FROM event_registrations er JOIN events e ON e.id=er.event_id ORDER BY er.created_at DESC LIMIT 500")); });

app.Run();


