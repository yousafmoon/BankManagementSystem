import { useState, type FormEvent } from "react";
import axios from "axios";
import { useNavigate } from "react-router-dom";
import { useAuth } from "../../context/useAuth";
import { login } from "../../services/authService";
import { getAuthRole } from "../../services/authStorage";
import { getRoleHome } from "../../utils/authRouting";

function Login() {
  const navigate = useNavigate();
  const { login: authenticate } = useAuth();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [errorMessage, setErrorMessage] = useState("");

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setErrorMessage("");

    if (!email.trim() || !password.trim()) {
      setErrorMessage("Please enter both your email and password.");
      return;
    }

    setIsSubmitting(true);

    try {
      const response = await login({
        email: email.trim(),
        password,
      });

      authenticate(response);
      navigate(getRoleHome(getAuthRole(response.token)), { replace: true });
    } catch (error: unknown) {
      if (axios.isAxiosError(error)) {
        const responseData: unknown = error.response?.data;
        const apiMessage =
          typeof responseData === "object" &&
          responseData !== null &&
          "message" in responseData &&
          typeof responseData.message === "string"
            ? responseData.message
            : null;
        setErrorMessage(
          apiMessage ??
            (error.response?.status === 401
              ? "Invalid email or password. Please try again."
              : "We could not sign you in. Please try again."),
        );
      } else {
        setErrorMessage("Something went wrong. Please try again.");
      }
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <main className="min-h-screen bg-slate-100 px-4 py-8 text-slate-900 sm:px-6 lg:px-8">
      <div className="mx-auto flex min-h-[calc(100vh-4rem)] max-w-6xl items-center justify-center">
        <section className="grid w-full overflow-hidden rounded-3xl bg-white shadow-2xl shadow-slate-300/50 lg:grid-cols-[0.9fr_1.1fr]">
          <div className="relative hidden overflow-hidden bg-[#0b1f3a] p-10 text-white lg:flex lg:flex-col lg:justify-between xl:p-14">
            <div className="absolute -right-24 -top-24 h-64 w-64 rounded-full border-[24px] border-white/10" />
            <div className="absolute -bottom-28 -left-20 h-72 w-72 rounded-full border-[28px] border-white/10" />
            <div className="relative">
              <div className="mb-12 flex items-center gap-3">
                <div className="flex h-11 w-11 items-center justify-center rounded-xl bg-cyan-400 text-xl font-bold text-[#0b1f3a]">
                  B
                </div>
                <span className="text-lg font-semibold tracking-wide">BMS</span>
              </div>
              <p className="mb-4 text-sm font-semibold uppercase tracking-[0.25em] text-cyan-300">
                Secure banking
              </p>
              <h1 className="max-w-sm text-4xl font-bold leading-tight xl:text-5xl">
                Your finances, securely in one place.
              </h1>
              <p className="mt-6 max-w-sm leading-7 text-slate-300">
                Manage your accounts with confidence through a simple and secure banking experience.
              </p>
            </div>
            <p className="relative text-sm text-slate-400">Bank Management System</p>
          </div>

          <div className="p-6 sm:p-10 lg:p-14">
            <div className="mx-auto max-w-md">
              <div className="mb-8 lg:hidden">
                <div className="mb-6 flex items-center gap-3">
                  <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-[#0b1f3a] text-lg font-bold text-cyan-300">
                    B
                  </div>
                  <span className="font-semibold text-[#0b1f3a]">BMS</span>
                </div>
              </div>

              <p className="text-sm font-semibold uppercase tracking-[0.2em] text-cyan-600">Welcome back</p>
              <h2 className="mt-2 text-3xl font-bold text-[#0b1f3a]">Sign in to your account</h2>
              <p className="mt-3 text-slate-500">Enter your details to access the Bank Management System.</p>

              <form className="mt-8 space-y-5" onSubmit={handleSubmit}>
                <div>
                  <label className="mb-2 block text-sm font-semibold text-slate-700" htmlFor="email">
                    Email address
                  </label>
                  <input
                    className="w-full rounded-xl border border-slate-200 bg-slate-50 px-4 py-3.5 text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-cyan-500 focus:bg-white focus:ring-4 focus:ring-cyan-500/10"
                    id="email"
                    name="email"
                    type="email"
                    autoComplete="email"
                    placeholder="you@example.com"
                    value={email}
                    onChange={(event) => setEmail(event.target.value)}
                    disabled={isSubmitting}
                  />
                </div>

                <div>
                  <div className="mb-2 flex items-center justify-between">
                    <label className="block text-sm font-semibold text-slate-700" htmlFor="password">
                      Password
                    </label>
                    <button
                      className="text-sm font-semibold text-cyan-700 hover:text-cyan-900"
                      type="button"
                      onClick={() => setShowPassword((isVisible) => !isVisible)}
                    >
                      {showPassword ? "Hide" : "Show"}
                    </button>
                  </div>
                  <input
                    className="w-full rounded-xl border border-slate-200 bg-slate-50 px-4 py-3.5 text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-cyan-500 focus:bg-white focus:ring-4 focus:ring-cyan-500/10"
                    id="password"
                    name="password"
                    type={showPassword ? "text" : "password"}
                    autoComplete="current-password"
                    placeholder="Enter your password"
                    value={password}
                    onChange={(event) => setPassword(event.target.value)}
                    disabled={isSubmitting}
                  />
                </div>

                {errorMessage && (
                  <p className="rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700" role="alert">
                    {errorMessage}
                  </p>
                )}

                <button
                  className="flex w-full items-center justify-center gap-3 rounded-xl bg-[#0b1f3a] px-4 py-3.5 font-semibold text-white shadow-lg shadow-[#0b1f3a]/20 transition hover:bg-[#123258] focus:outline-none focus:ring-4 focus:ring-[#0b1f3a]/20 disabled:cursor-not-allowed disabled:opacity-70"
                  type="submit"
                  disabled={isSubmitting}
                >
                  {isSubmitting && (
                    <span className="h-5 w-5 animate-spin rounded-full border-2 border-white/30 border-t-white" aria-hidden="true" />
                  )}
                  {isSubmitting ? "Signing in..." : "Sign in"}
                </button>
              </form>

              <p className="mt-8 text-center text-xs text-slate-400">
                Your account security is our highest priority.
              </p>
            </div>
          </div>
        </section>
      </div>
    </main>
  );
}

export default Login;
