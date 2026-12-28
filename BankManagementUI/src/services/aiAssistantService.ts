
import api from "./api";

export interface ChatMessage {
  role: "user" | "assistant";
  content: string;
}

export interface AIConversation {
  id: number;
  title: string;
  createdAt: string;
  updatedAt: string;
}

export interface AIConversationDetail extends AIConversation {
  messages: ChatMessage[];
}

interface AIChatResponse {
  response: string;
}

// Create a new conversation
export async function createAIConversation(): Promise<AIConversation> {
  const result = await api.post<AIConversation>("/AI/conversations");
  return result.data;
}

// Get all conversations belonging to the logged-in customer
export async function getAIConversations(): Promise<AIConversation[]> {
  const result = await api.get<AIConversation[]>("/AI/conversations");
  return result.data;
}

// Load one conversation with its messages
export async function getAIConversation(
  conversationId: number,
): Promise<AIConversationDetail> {
  const result = await api.get<AIConversationDetail>(
    `/AI/conversations/${conversationId}`,
  );

  return result.data;
}

// Send a message to an existing conversation
export async function sendAIChatMessage(
  conversationId: number,
  content: string,
): Promise<AIChatResponse> {
  const result = await api.post<AIChatResponse>(
    `/AI/conversations/${conversationId}/messages`,
    { content },
  );

  return result.data;
}
