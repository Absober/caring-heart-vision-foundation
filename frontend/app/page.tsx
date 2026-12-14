import fs from "fs";
import path from "path";
import PublicClient from "./public-client";

export default function HomePage() {
  const file = path.join(process.cwd(), "app", "_body_public.html");
  const body = fs.readFileSync(file, "utf8");
  return <PublicClient body={body} />;
}
