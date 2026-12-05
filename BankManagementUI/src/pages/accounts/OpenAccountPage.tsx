import { Link } from "react-router-dom";

function OpenAccountPage() {
  return (
    <section className="mx-auto max-w-3xl rounded-xl border border-amber-200 bg-amber-50 p-6 sm:p-8">
      <p className="text-sm font-semibold uppercase tracking-[0.16em] text-amber-800">
        Account opening unavailable
      </p>
      <h2 className="mt-2 text-2xl font-bold text-[#0b1f3a]">
        The API requires a customer ID in the request
      </h2>
      <p className="mt-3 leading-6 text-amber-950">
        The bank-account create endpoint accepts a customer ID from the client
        and checks it against the JWT. This application does not send customer
        IDs in account-opening requests. The backend must derive the customer
        from the authenticated claim before this flow can be safely enabled.
      </p>
      <Link
        className="mt-5 inline-flex rounded-lg bg-[#0b1f3a] px-4 py-2 font-semibold text-white hover:bg-[#123258]"
        to="/accounts"
      >
        Return to my accounts
      </Link>
    </section>
  );
}

export default OpenAccountPage;
