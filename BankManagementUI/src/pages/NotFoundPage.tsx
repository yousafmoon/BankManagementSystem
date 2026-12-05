import { Link } from "react-router-dom";

function NotFoundPage() {
  return (
    <main className="flex min-h-screen items-center justify-center bg-slate-100 px-4">
      <section className="w-full max-w-lg rounded-2xl border border-slate-200 bg-white p-8 text-center shadow-sm">
        <p className="text-sm font-semibold uppercase tracking-[0.16em] text-cyan-700">
          Error 404
        </p>
        <h1 className="mt-2 text-2xl font-bold text-[#0b1f3a]">
          Page not found
        </h1>
        <p className="mt-3 text-slate-600">
          The page you requested does not exist.
        </p>
        <Link
          className="mt-6 inline-flex rounded-lg bg-[#0b1f3a] px-4 py-2 font-semibold text-white hover:bg-[#123258]"
          to="/"
        >
          Go to your dashboard
        </Link>
      </section>
    </main>
  );
}

export default NotFoundPage;
