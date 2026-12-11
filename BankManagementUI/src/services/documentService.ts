
import api from "./api";
import type { DocumentResponse } from "../types/document";

// GET: Retrieve documents belonging to the logged-in customer
export async function getMyDocuments(
  signal?: AbortSignal,
): Promise<DocumentResponse[]> {
  const response = await api.get<DocumentResponse[]>("/Documents", {
    signal,
  });

  return response.data;
}

// POST: Upload a document
export async function uploadDocument(
  file: File,
): Promise<DocumentResponse> {
  const formData = new FormData();
  formData.append("file", file);

  const response = await api.post<DocumentResponse>(
    "/Documents/upload",
    formData,
    {
      headers: {
        "Content-Type": "multipart/form-data",
      },
    },
  );

  return response.data;
}

// GET: Download a document
export async function downloadDocument(
  blobName: string,
): Promise<Blob> {
  const response = await api.get(
    `/Documents/download/${encodeURIComponent(blobName)}`,
    {
      responseType: "blob",
    },
  );

  return response.data;
}

// DELETE: Delete a document
export async function deleteDocument(
  blobName: string,
): Promise<void> {
  await api.delete(
    `/Documents/${encodeURIComponent(blobName)}`,
  );
}
