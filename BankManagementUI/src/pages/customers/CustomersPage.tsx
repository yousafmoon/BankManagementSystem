import { useCallback, useEffect, useState, type FormEvent } from "react";
import type {
  CustomerCreateRequest,
  CustomerResponse,
} from "../../types/customer";
import {
  createCustomer,
  deleteCustomer,
  getCustomer,
  getCustomers,
  updateCustomer,
} from "../../services/customerService";
import { getApiErrorMessage } from "../../services/apiErrors";
import { formatDate } from "../../utils/formatting";

type CustomersState =
  | { status: "loading" }
  | { status: "error"; message: string }
  | { status: "loaded"; customers: CustomerResponse[] };

const emptyForm: CustomerCreateRequest = {
  firstName: "",
  lastName: "",
  email: "",
  phone: "",
};

function CustomersPage() {
  const [state, setState] = useState<CustomersState>({ status: "loading" });
  const [form, setForm] = useState<CustomerCreateRequest>(emptyForm);
  const [editingCustomerId, setEditingCustomerId] = useState<number | null>(
    null,
  );
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [search, setSearch] = useState("");
  const [customerDetails, setCustomerDetails] =
    useState<CustomerResponse | null>(null);
  const [isLoadingDetails, setIsLoadingDetails] = useState(false);
  const [message, setMessage] = useState("");
  const [isError, setIsError] = useState(false);

  const loadCustomers = useCallback(async (signal?: AbortSignal) => {
    try {
      const customers = await getCustomers(signal);
      setState({ status: "loaded", customers });
    } catch (error: unknown) {
      if (!signal?.aborted) {
        setState({
          status: "error",
          message: getApiErrorMessage(error, "Customers could not be loaded."),
        });
      }
    }
  }, []);

  useEffect(() => {
    const controller = new AbortController();
    void Promise.resolve().then(() => loadCustomers(controller.signal));
    return () => controller.abort();
  }, [loadCustomers]);

  function resetForm() {
    setForm(emptyForm);
    setEditingCustomerId(null);
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setMessage("");
    setIsError(false);
    const request = {
      firstName: form.firstName.trim(),
      lastName: form.lastName.trim(),
      email: form.email.trim(),
      phone: form.phone?.trim() || null,
    };

    if (!request.firstName || !request.lastName || !request.email) {
      setMessage("Enter a first name, last name, and email address.");
      setIsError(true);
      return;
    }

    setIsSubmitting(true);
    try {
      if (editingCustomerId === null) {
        await createCustomer(request);
        setMessage("Customer created.");
      } else {
        await updateCustomer(editingCustomerId, request);
        setMessage("Customer updated.");
      }
      setIsError(false);
      resetForm();
      await loadCustomers();
    } catch (error: unknown) {
      setMessage(
        getApiErrorMessage(error, "The customer could not be saved."),
      );
      setIsError(true);
    } finally {
      setIsSubmitting(false);
    }
  }

  function startEditing(customer: CustomerResponse) {
    setEditingCustomerId(customer.id);
    setForm({
      firstName: customer.firstName,
      lastName: customer.lastName,
      email: customer.email,
      phone: customer.phone,
    });
    setMessage("");
  }

  async function showDetails(customerId: number) {
    setIsLoadingDetails(true);
    setCustomerDetails(null);
    setMessage("");
    try {
      setCustomerDetails(await getCustomer(customerId));
    } catch (error: unknown) {
      setMessage(
        getApiErrorMessage(error, "Customer details could not be loaded."),
      );
      setIsError(true);
    } finally {
      setIsLoadingDetails(false);
    }
  }

  async function handleDelete(customer: CustomerResponse) {
    if (
      !window.confirm(
        `Delete customer ${customer.firstName} ${customer.lastName}?`,
      )
    ) {
      return;
    }

    setIsSubmitting(true);
    setMessage("");
    try {
      await deleteCustomer(customer.id);
      setMessage("Customer deleted.");
      setIsError(false);
      if (editingCustomerId === customer.id) {
        resetForm();
      }
      await loadCustomers();
    } catch (error: unknown) {
      setMessage(
        getApiErrorMessage(error, "The customer could not be deleted."),
      );
      setIsError(true);
    } finally {
      setIsSubmitting(false);
    }
  }

  const visibleCustomers =
    state.status === "loaded"
      ? state.customers.filter((customer) =>
          [
            customer.firstName,
            customer.lastName,
            customer.email,
            customer.phone ?? "",
          ]
            .join(" ")
            .toLocaleLowerCase()
            .includes(search.trim().toLocaleLowerCase()),
        )
      : [];

  return (
    <div className="mx-auto max-w-7xl space-y-6">
      <section>
        <p className="text-sm font-semibold uppercase tracking-[0.16em] text-cyan-700">
          Administration
        </p>
        <h2 className="mt-2 text-2xl font-bold text-[#0b1f3a]">
          Customer management
        </h2>
        <p className="mt-2 text-slate-600">
          Manage customer records through the Admin-authorized customer API.
        </p>
      </section>

      {message && (
        <p
          className={`rounded-lg p-4 text-sm ${
            isError
              ? "border border-red-200 bg-red-50 text-red-700"
              : "border border-green-200 bg-green-50 text-green-800"
          }`}
          role={isError ? "alert" : "status"}
        >
          {message}
        </p>
      )}

      <section className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
        <h3 className="font-bold text-[#0b1f3a]">
          {editingCustomerId === null ? "Add customer" : "Edit customer"}
        </h3>
        <form
          className="mt-4 grid gap-4 sm:grid-cols-2"
          onSubmit={(event) => void handleSubmit(event)}
        >
          <label className="text-sm font-medium text-slate-700">
            First name
            <input
              className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2"
              maxLength={50}
              onChange={(event) =>
                setForm((current) => ({
                  ...current,
                  firstName: event.target.value,
                }))
              }
              required
              value={form.firstName}
            />
          </label>
          <label className="text-sm font-medium text-slate-700">
            Last name
            <input
              className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2"
              maxLength={50}
              onChange={(event) =>
                setForm((current) => ({
                  ...current,
                  lastName: event.target.value,
                }))
              }
              required
              value={form.lastName}
            />
          </label>
          <label className="text-sm font-medium text-slate-700">
            Email
            <input
              className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2"
              maxLength={100}
              onChange={(event) =>
                setForm((current) => ({
                  ...current,
                  email: event.target.value,
                }))
              }
              required
              type="email"
              value={form.email}
            />
          </label>
          <label className="text-sm font-medium text-slate-700">
            Phone
            <input
              className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2"
              maxLength={20}
              onChange={(event) =>
                setForm((current) => ({
                  ...current,
                  phone: event.target.value,
                }))
              }
              value={form.phone ?? ""}
            />
          </label>
          <div className="flex flex-wrap gap-3 sm:col-span-2">
            <button
              className="rounded-lg bg-[#0b1f3a] px-4 py-2 font-semibold text-white hover:bg-[#123258] disabled:opacity-50"
              disabled={isSubmitting}
              type="submit"
            >
              {isSubmitting
                ? "Saving..."
                : editingCustomerId === null
                  ? "Create customer"
                  : "Save changes"}
            </button>
            {editingCustomerId !== null && (
              <button
                className="rounded-lg border border-slate-300 px-4 py-2 font-semibold text-slate-700"
                onClick={resetForm}
                type="button"
              >
                Cancel
              </button>
            )}
          </div>
        </form>
      </section>

      {state.status === "loading" && (
        <p className="rounded-xl bg-white p-6 text-slate-600" role="status">
          Loading customers...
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
      {state.status === "loaded" && state.customers.length === 0 && (
        <p className="rounded-xl border border-slate-200 bg-white p-6 text-slate-600">
          No customers were returned by the API.
        </p>
      )}
      {state.status === "loaded" && state.customers.length > 0 && (
        <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
          <div className="border-b border-slate-100 p-4">
            <label className="block text-sm font-medium text-slate-700">
              Search customers
              <input
                className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 sm:max-w-md"
                onChange={(event) => setSearch(event.target.value)}
                placeholder="Search name, email or phone"
                type="search"
                value={search}
              />
            </label>
          </div>
          <div className="overflow-x-auto">
            <table className="min-w-[760px] w-full text-left text-sm">
              <thead className="bg-slate-50 text-xs uppercase text-slate-500">
                <tr>
                  <th className="px-4 py-3">Name</th>
                  <th className="px-4 py-3">Email</th>
                  <th className="px-4 py-3">Phone</th>
                  <th className="px-4 py-3">Created</th>
                  <th className="px-4 py-3">Actions</th>
                </tr>
              </thead>
              <tbody>
                {visibleCustomers.length === 0 ? (
                  <tr>
                    <td
                      className="px-4 py-8 text-center text-slate-500"
                      colSpan={5}
                    >
                      No customers match this search.
                    </td>
                  </tr>
                ) : (
                  visibleCustomers.map((customer) => (
                  <tr className="border-t border-slate-100" key={customer.id}>
                    <td className="px-4 py-4 font-medium text-slate-900">
                      {customer.firstName} {customer.lastName}
                    </td>
                    <td className="px-4 py-4 text-slate-600">
                      {customer.email}
                    </td>
                    <td className="px-4 py-4 text-slate-600">
                      {customer.phone ?? "Not provided"}
                    </td>
                    <td className="whitespace-nowrap px-4 py-4 text-slate-600">
                      {formatDate(customer.createdAt)}
                    </td>
                    <td className="space-x-3 whitespace-nowrap px-4 py-4">
                      <button
                        className="font-semibold text-slate-700 hover:text-slate-950"
                        onClick={() => void showDetails(customer.id)}
                        type="button"
                      >
                        Details
                      </button>
                      <button
                        className="font-semibold text-cyan-800 hover:text-cyan-950"
                        disabled={isSubmitting}
                        onClick={() => startEditing(customer)}
                        type="button"
                      >
                        Edit
                      </button>
                      <button
                        className="font-semibold text-red-700 hover:text-red-900 disabled:opacity-50"
                        disabled={isSubmitting}
                        onClick={() => void handleDelete(customer)}
                        type="button"
                      >
                        Delete
                      </button>
                    </td>
                  </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </section>
      )}
      {isLoadingDetails && (
        <p className="rounded-xl bg-white p-5 text-slate-600" role="status">
          Loading customer details...
        </p>
      )}
      {customerDetails && (
        <section className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
          <h3 className="font-bold text-[#0b1f3a]">Customer details</h3>
          <dl className="mt-4 grid gap-3 text-sm sm:grid-cols-2">
            <div>
              <dt className="text-slate-500">Customer ID</dt>
              <dd className="font-medium">{customerDetails.id}</dd>
            </div>
            <div>
              <dt className="text-slate-500">Name</dt>
              <dd className="font-medium">
                {customerDetails.firstName} {customerDetails.lastName}
              </dd>
            </div>
            <div>
              <dt className="text-slate-500">Email</dt>
              <dd className="font-medium">{customerDetails.email}</dd>
            </div>
            <div>
              <dt className="text-slate-500">Phone</dt>
              <dd className="font-medium">
                {customerDetails.phone ?? "Not provided"}
              </dd>
            </div>
            <div>
              <dt className="text-slate-500">Created</dt>
              <dd className="font-medium">
                {formatDate(customerDetails.createdAt)}
              </dd>
            </div>
          </dl>
        </section>
      )}
    </div>
  );
}

export default CustomersPage;
