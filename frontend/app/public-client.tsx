"use client";

import { useEffect } from "react";

export default function PublicClient({ body }: { body: string }) {
  useEffect(() => {
    // Load the existing public JS after markup is in the DOM.
    const existing = document.querySelector('script[data-chvf-public="1"]') as HTMLScriptElement | null;
    if (existing) return;
    const s = document.createElement("script");
    s.src = "/js/app.js?v=20261230d";
    s.defer = true;
    s.setAttribute("data-chvf-public", "1");
    document.body.appendChild(s);
  }, []);

  return <div dangerouslySetInnerHTML={{ __html: body }} suppressHydrationWarning />;
}
