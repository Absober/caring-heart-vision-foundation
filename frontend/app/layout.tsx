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
        <link href="https://fonts.googleapis.com/css2?family=DM+Sans:ital,opsz,wght@0,9..40,400;0,9..40,500;0,9..40,600;0,9..40,700;0,9..40,800&amp;family=Fraunces:opsz,wght@9..144,500;9..144,600;9..144,700&amp;display=swap" rel="stylesheet" />
        <link rel="stylesheet" href="/css/styles.css?v=20261221" />
      </head>
      <body>{children}</body>
    </html>
  );
}
