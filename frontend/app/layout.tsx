import type { Metadata } from "next";
// global styles served from /public/css/styles.css via link tag

export const metadata: Metadata = {
  title: "Caring Heart Vision Foundation | From Our Heart to Their Hands",
  description: "Caring Heart Vision Foundation is a humanitarian organization in Mbeya, Tanzania, serving orphans, people with disabilities, prisoners, and vulnerable communities with compassion and dignity.",
};

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="en">
      <head>
        <link rel="preconnect" href="https://fonts.googleapis.com" />
        <link rel="preconnect" href="https://fonts.gstatic.com" crossOrigin="anonymous" />
        <link href="https://fonts.googleapis.com/css2?family=Fraunces:ital,opsz,wght@0,9..144,500;0,9..144,600;0,9..144,700;1,9..144,500;1,9..144,600&amp;family=Plus+Jakarta+Sans:wght@400;500;600;700;800&amp;display=swap" rel="stylesheet" />
        <link rel="stylesheet" href="/css/styles.css?v=20261230b" />
      </head>
      <body>{children}</body>
    </html>
  );
}
