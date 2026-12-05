import { useEffect, useState } from "react";
import { getApiErrorMessage } from "../../services/apiErrors";
import { getMyCustomerProfile } from "../../services/customerService";
import type { CustomerResponse } from "../../types/customer";
import { formatDate } from "../../utils/formatting";

type ProfileState =
  | { status: "loading" }
  | { status: "error"; message: string }
  | { status: "loaded"; profile: CustomerResponse };

function MyProfilePage() {
  const [state, setState] = useState<ProfileState>({ status: "loading" });

  useEffect(() => {
    const controller = new AbortController();
    getMyCustomerProfile(controller.signal)
      .then((profile) => {
        if (!controller.signal.aborted) {
          setState({ status: "loaded", profile });
        }
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setState({
            status: "error",
            message: getApiErrorMessage(error, "Your profile could not be loaded."),
          });
        }
      });

    return () => controller.abort();
  }, []);

  return (
    <div className="mx-auto max-w-4xl space-y-6">
      <section>
        <p className="text-sm font-semibold uppercase tracking-[0.16em] text-cyan-700">
          Customer banking
        </p>
        <h2 className="mt-2 text-2xl font-bold text-[#0b1f3a]">My profile</h2>
        <p className="mt-2 text-slate-600">
          Profile information returned for your authenticated customer account.
        </p>
      </section>

      <aside className="rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm text-amber-900">
        Profile editing is not available: the backend exposes a customer-only
        profile read endpoint, while profile updates are Admin-authorized.
      </aside>

      {state.status === "loading" && (
        <p className="rounded-xl bg-white p-6 text-slate-600" role="status">
          Loading your profile...
        </p>
      )}
      {state.status === "error" && (
        <p
          className="rounded-xl border border-red-200 bg-red-50 p-6 text-red-700"
          role="alert"
        >
          {state.message}
        </p>
      )}
      {state.status === "loaded" && (
        <section className="rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
          <dl className="grid gap-5 sm:grid-cols-2">
            <div>
              <dt className="text-sm text-slate-500">First name</dt>
              <dd className="mt-1 font-semibold text-slate-900">
                {state.profile.firstName}
              </dd>
            </div>
            <div>
              <dt className="text-sm text-slate-500">Last name</dt>
              <dd className="mt-1 font-semibold text-slate-900">
                {state.profile.lastName}
              </dd>
            </div>
            <div>
              <dt className="text-sm text-slate-500">Email</dt>
              <dd className="mt-1 font-semibold text-slate-900">
                {state.profile.email}
              </dd>
            </div>
            <div>
              <dt className="text-sm text-slate-500">Phone</dt>
              <dd className="mt-1 font-semibold text-slate-900">
                {state.profile.phone ?? "Not provided"}
              </dd>
            </div>
            <div>
              <dt className="text-sm text-slate-500">Customer since</dt>
              <dd className="mt-1 font-semibold text-slate-900">
                {formatDate(state.profile.createdAt)}
              </dd>
            </div>
          </dl>
        </section>
      )}
    </div>
  );
}

export default MyProfilePage;
