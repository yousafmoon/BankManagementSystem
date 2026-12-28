import { useEffect, useRef, useState, type FormEvent } from "react";
import { getApiErrorMessage } from "../../services/apiErrors";
import {
  createAIConversation,
  getAIConversations,
  getAIConversation,
  sendAIChatMessage,
  type AIConversation,
  type ChatMessage,
} from "../../services/aiAssistantService";

function AIAssistantPage() {
  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [conversations, setConversations] = useState<AIConversation[]>([]);
  const [conversationId, setConversationId] = useState<number | null>(null);
  const [draft, setDraft] = useState("");
  const [pendingPrompt, setPendingPrompt] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [isLoadingConversation, setIsLoadingConversation] = useState(false);
  const [errorMessage, setErrorMessage] = useState("");

  const isSubmittingRef = useRef(false);
  const messagesEndRef = useRef<HTMLDivElement>(null);

  // Load previous conversations when the component mounts.
  useEffect(() => {
    let isActive = true;

    getAIConversations()
      .then((result) => {
        if (isActive) {
          setConversations(result);
        }
      })
      .catch((error: unknown) => {
        if (isActive) {
          setErrorMessage(
            getApiErrorMessage(
              error,
              "Previous conversations could not be loaded.",
            ),
          );
        }
      })
      .finally(() => {
        if (isActive) {
          setIsLoading(false);
        }
      });

    return () => {
      isActive = false;
    };
  }, []);

  useEffect(() => {
    messagesEndRef.current?.scrollIntoView({ behavior: "smooth" });
  }, [messages, pendingPrompt]);

  function handleNewConversation() {
    if (isSubmittingRef.current || isLoadingConversation) {
      return;
    }

    setConversationId(null);
    setMessages([]);
    setDraft("");
    setErrorMessage("");
    setPendingPrompt(null);
  }

  async function handleSelectConversation(id: number) {
    if (isSubmittingRef.current || isLoadingConversation) {
      return;
    }

    try {
      setIsLoadingConversation(true);
      setErrorMessage("");

      const result = await getAIConversation(id);

      setConversationId(result.id);
      setMessages(result.messages);
      setDraft("");
    } catch (error: unknown) {
      setErrorMessage(
        getApiErrorMessage(error, "This conversation could not be loaded."),
      );
    } finally {
      setIsLoadingConversation(false);
    }
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    const prompt = draft.trim();

    if (!prompt || isSubmittingRef.current || isLoadingConversation) {
      return;
    }

    isSubmittingRef.current = true;
    setIsSubmitting(true);
    setPendingPrompt(prompt);
    setErrorMessage("");

    try {
      let activeConversationId = conversationId;

      // Create a conversation when the customer starts a new chat.
      if (activeConversationId === null) {
        const conversation = await createAIConversation();

        activeConversationId = conversation.id;
        setConversationId(conversation.id);

        setConversations((current) => [conversation, ...current]);
      }

      const result = await sendAIChatMessage(activeConversationId, prompt);

      setMessages((currentMessages) => [
        ...currentMessages,
        { role: "user", content: prompt },
        { role: "assistant", content: result.response },
      ]);

      setDraft("");

      // Refresh titles and updated timestamps.
      const updatedConversations = await getAIConversations();
      setConversations(updatedConversations);
    } catch (error: unknown) {
      setErrorMessage(
        getApiErrorMessage(
          error,
          "Your message could not be sent. Please try again.",
        ),
      );
    } finally {
      isSubmittingRef.current = false;
      setIsSubmitting(false);
      setPendingPrompt(null);
    }
  }

  function handlePromptKeyDown(
    event: React.KeyboardEvent<HTMLTextAreaElement>,
  ) {
    if (
      event.key === "Enter" &&
      !event.shiftKey &&
      !event.nativeEvent.isComposing
    ) {
      event.preventDefault();
      event.currentTarget.form?.requestSubmit();
    }
  }

  return (
    <div className="mx-auto max-w-7xl space-y-6">
      <section>
        <p className="text-sm font-semibold uppercase tracking-[0.16em] text-cyan-700">
          Digital banking support
        </p>

        <h2 className="mt-2 text-2xl font-bold text-[#0b1f3a] sm:text-3xl">
          AI Assistant
        </h2>

        <p className="mt-2 max-w-2xl text-slate-600">
          Ask a question about banking services and get help from your
          assistant.
        </p>
      </section>

      <div className="grid gap-5 lg:grid-cols-[280px_minmax(0,1fr)]">
        {/* Conversation sidebar */}
        <aside className="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
          <div className="border-b border-slate-100 p-4">
            <button
              className="w-full rounded-xl bg-[#0b1f3a] px-4 py-3 text-sm font-semibold text-white transition hover:bg-[#123258] disabled:opacity-50"
              disabled={isSubmitting || isLoadingConversation}
              onClick={handleNewConversation}
              type="button"
            >
              + New Conversation
            </button>
          </div>

          <div className="p-4">
            <h3 className="mb-3 text-xs font-bold uppercase tracking-wider text-slate-500">
              Previous conversations
            </h3>

            {isLoading ? (
              <p className="py-4 text-center text-sm text-slate-500">
                Loading conversations...
              </p>
            ) : conversations.length === 0 ? (
              <p className="py-4 text-center text-sm text-slate-500">
                No previous conversations.
              </p>
            ) : (
              <div className="max-h-[28rem] space-y-2 overflow-y-auto">
                {conversations.map((conversation) => {
                  const isActive = conversation.id === conversationId;

                  return (
                    <button
                      className={`w-full rounded-xl border p-3 text-left transition ${
                        isActive
                          ? "border-cyan-300 bg-cyan-50"
                          : "border-transparent bg-slate-50 hover:border-slate-200 hover:bg-slate-100"
                      }`}
                      disabled={isSubmitting || isLoadingConversation}
                      key={conversation.id}
                      onClick={() =>
                        void handleSelectConversation(conversation.id)
                      }
                      type="button"
                    >
                      <p className="truncate text-sm font-semibold text-[#0b1f3a]">
                        {conversation.title}
                      </p>

                      <p className="mt-1 text-xs text-slate-500">
                        {new Date(conversation.updatedAt).toLocaleDateString()}
                      </p>
                    </button>
                  );
                })}
              </div>
            )}
          </div>
        </aside>

        {/* Chat area */}
        <section className="flex min-w-0 flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
          <div className="flex items-center justify-between gap-4 border-b border-slate-100 px-5 py-4 sm:px-6">
            <div className="flex items-center gap-3">
              <div
                aria-hidden="true"
                className="flex h-11 w-11 items-center justify-center rounded-xl bg-[#0b1f3a] text-sm font-bold text-cyan-200"
              >
                AI
              </div>

              <div>
                <h3 className="font-bold text-[#0b1f3a]">Banking Assistant</h3>

                <p className="text-sm text-slate-500">
                  Ask us anything about your banking
                </p>
              </div>
            </div>

            <span className="inline-flex items-center gap-2 rounded-full bg-emerald-50 px-3 py-1.5 text-xs font-semibold text-emerald-800">
              <span
                aria-hidden="true"
                className="h-2 w-2 rounded-full bg-emerald-500"
              />
              Ready
            </span>
          </div>

          <div
            aria-live="polite"
            aria-relevant="additions text"
            className="flex min-h-[24rem] max-h-[60vh] flex-1 flex-col gap-5 overflow-y-auto bg-slate-50/70 p-4 sm:p-6"
            role="log"
          >
            {isLoadingConversation ? (
              <p className="m-auto text-sm text-slate-500">
                Loading conversation...
              </p>
            ) : messages.length === 0 && !pendingPrompt ? (
              <div className="m-auto max-w-md text-center">
                <div
                  aria-hidden="true"
                  className="mx-auto flex h-14 w-14 items-center justify-center rounded-2xl bg-cyan-50 text-lg font-bold text-cyan-800"
                >
                  AI
                </div>

                <h4 className="mt-4 text-lg font-bold text-[#0b1f3a]">
                  How can I help today?
                </h4>

                <p className="mt-2 text-sm leading-6 text-slate-600">
                  Ask about using your accounts, making transactions, or
                  navigating banking services.
                </p>
              </div>
            ) : (
              messages.map((message, index) => {
                const isUser = message.role === "user";

                return (
                  <div
                    className={`flex items-end gap-3 ${
                      isUser ? "justify-end" : "justify-start"
                    }`}
                    key={`${message.role}-${index}`}
                  >
                    {!isUser && (
                      <span
                        aria-hidden="true"
                        className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-[#0b1f3a] text-[10px] font-bold text-cyan-200"
                      >
                        AI
                      </span>
                    )}

                    <p
                      className={`max-w-[85%] whitespace-pre-wrap break-words rounded-2xl px-4 py-3 text-sm leading-6 sm:max-w-[75%] ${
                        isUser
                          ? "rounded-br-md bg-[#0b1f3a] text-white"
                          : "rounded-bl-md border border-slate-200 bg-white text-slate-800 shadow-sm"
                      }`}
                    >
                      {message.content}
                    </p>

                    {isUser && (
                      <span
                        aria-hidden="true"
                        className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-cyan-100 text-xs font-bold text-cyan-900"
                      >
                        You
                      </span>
                    )}
                  </div>
                );
              })
            )}

            {pendingPrompt && (
              <>
                <div className="flex items-end justify-end gap-3">
                  <p className="max-w-[85%] whitespace-pre-wrap break-words rounded-2xl rounded-br-md bg-[#0b1f3a] px-4 py-3 text-sm leading-6 text-white sm:max-w-[75%]">
                    {pendingPrompt}
                  </p>

                  <span
                    aria-hidden="true"
                    className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-cyan-100 text-xs font-bold text-cyan-900"
                  >
                    You
                  </span>
                </div>

                <div className="flex items-end gap-3">
                  <span
                    aria-hidden="true"
                    className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-[#0b1f3a] text-[10px] font-bold text-cyan-200"
                  >
                    AI
                  </span>

                  <p
                    className="flex items-center gap-2 rounded-2xl rounded-bl-md border border-slate-200 bg-white px-4 py-3 text-sm text-slate-600 shadow-sm"
                    role="status"
                  >
                    <span
                      aria-hidden="true"
                      className="h-2 w-2 animate-pulse rounded-full bg-cyan-600"
                    />
                    Assistant is thinking...
                  </p>
                </div>
              </>
            )}

            <div ref={messagesEndRef} />
          </div>

          {errorMessage && (
            <p
              className="mx-4 mt-4 rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700 sm:mx-6"
              role="alert"
            >
              {errorMessage}
            </p>
          )}

          <form
            className="border-t border-slate-100 p-4 sm:p-6"
            onSubmit={(event) => void handleSubmit(event)}
          >
            <label className="sr-only" htmlFor="assistant-prompt">
              Your message
            </label>

            <div className="flex flex-col gap-3 sm:flex-row sm:items-end">
              <textarea
                className="min-h-12 flex-1 resize-y rounded-xl border border-slate-300 bg-white px-4 py-3 text-sm text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-cyan-700 focus:ring-4 focus:ring-cyan-100 disabled:bg-slate-50"
                disabled={isSubmitting || isLoadingConversation || isLoading}
                id="assistant-prompt"
                onChange={(event) => setDraft(event.target.value)}
                onKeyDown={handlePromptKeyDown}
                placeholder="Type your question..."
                rows={2}
                value={draft}
              />

              <button
                className="inline-flex min-h-12 items-center justify-center gap-2 rounded-xl bg-[#0b1f3a] px-5 py-3 text-sm font-semibold text-white transition hover:bg-[#123258] focus:outline-none focus:ring-4 focus:ring-cyan-200 disabled:cursor-not-allowed disabled:opacity-50 sm:min-w-32"
                disabled={
                  !draft.trim() ||
                  isSubmitting ||
                  isLoadingConversation ||
                  isLoading
                }
                type="submit"
              >
                {isSubmitting ? (
                  <>
                    <span
                      aria-hidden="true"
                      className="h-4 w-4 animate-spin rounded-full border-2 border-white/40 border-t-white"
                    />
                    Sending
                  </>
                ) : (
                  "Send"
                )}
              </button>
            </div>

            <p className="mt-3 text-xs text-slate-500">
              Press Enter to send, or Shift+Enter for a new line. Never share
              passwords, PINs, or one-time codes.
            </p>
          </form>
        </section>
      </div>
    </div>
  );
}

export default AIAssistantPage;
