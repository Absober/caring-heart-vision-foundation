"use client";

import { useEffect } from "react";

export default function AdminClient({ body }: { body: string }) {
  useEffect(() => {
    document.body.classList.add("admin-body");
    document.title = "Admin Portal | Caring Heart Vision Foundation";
    const existing = document.querySelector('script[data-chvf-admin="1"]') as HTMLScriptElement | null;
    if (existing) return;
    const s = document.createElement("script");
    s.src = "/js/admin.js?v=20261231a";
    s.defer = true;
    s.setAttribute("data-chvf-admin", "1");
    document.body.appendChild(s);
    return () => { document.body.classList.remove("admin-body"); };
  }, []);

  return <div dangerouslySetInnerHTML={{ __html: body }} suppressHydrationWarning />;
}
