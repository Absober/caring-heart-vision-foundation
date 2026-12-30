"""Local-only admin password recovery tool.

Requires direct access to the server's SQLite database file. Run from the backend folder:

    python reset_admin_password.py --email nehemia@gmail.com

You will be prompted for the new password (minimum 10 characters).
Use --new-password only in non-interactive trusted environments.
"""
import argparse
import getpass
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

from app.db import connect, resolve_db_path
from app.security import hash_password, is_email


def main() -> int:
    parser = argparse.ArgumentParser(description="Reset a Caring Heart Vision Foundation admin password locally")
    parser.add_argument("--email", help="Administrator email address")
    parser.add_argument("--new-password", help="New password (min 10 chars); prompted securely if omitted")
    parser.add_argument("--db", help="Optional path to the SQLite database file")
    args = parser.parse_args()

    email = (args.email or input("Admin email: ")).strip().lower()
    password = args.new_password or getpass.getpass("New password (min 10 characters): ")

    if not is_email(email):
        print("Please enter a valid email address.")
        return 1
    if len(password) < 10:
        print("Password must be at least 10 characters.")
        return 1

    db_path = resolve_db_path()
    if args.db:
        from pathlib import Path
        db_path = Path(args.db)

    conn = connect(db_path)
    try:
        row = conn.execute("SELECT id,name,email,role FROM users WHERE email=?", (email,)).fetchone()
        if not row:
            print("No administrator account found with that email.")
            return 1
        conn.execute(
            "UPDATE users SET password_hash=?, updated_at=datetime('now') WHERE id=?",
            (hash_password(password), row["id"]),
        )
        conn.execute("DELETE FROM sessions WHERE user_id=?", (row["id"],))
        conn.execute("DELETE FROM password_reset_tokens WHERE user_id=?", (row["id"],))
        conn.commit()
        print(f"Password updated for {row['email']} ({row['name']}, {row['role']}). You can now sign in.")
        return 0
    finally:
        conn.close()


if __name__ == "__main__":
    sys.exit(main())
