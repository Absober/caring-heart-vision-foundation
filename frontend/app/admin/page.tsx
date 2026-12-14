import fs from "fs";
import path from "path";
import AdminClient from "./admin-client";

export default function AdminPage() {
  const file = path.join(process.cwd(), "app", "_body_admin.html");
  const body = fs.readFileSync(file, "utf8");
  return <AdminClient body={body} />;
}
