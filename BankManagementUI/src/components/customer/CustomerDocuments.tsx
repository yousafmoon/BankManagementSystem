import { useEffect, useRef, useState } from "react";
import type { DocumentResponse } from "../../types/document";
import {
  deleteDocument,
  downloadDocument,
  getMyDocuments,
  uploadDocument,
} from "../../services/documentService";
import { getApiErrorMessage } from "../../services/apiErrors";
import { formatDate } from "../../utils/formatting";

type DocumentsState =
  | { status: "loading" }
  | { status: "error"; message: string }
  | { status: "loaded"; documents: DocumentResponse[] };

const MAX_FILE_SIZE = 10 * 1024 * 1024;
const ALLOWED_EXTENSIONS = [".pdf", ".jpg", ".jpeg", ".png"];

function formatFileSize(size: number): string {
  if (size < 1024) return `${size} B`;
  if (size < 1024 * 1024) return `${(size / 1024).toFixed(1)} KB`;

  return `${(size / (1024 * 1024)).toFixed(2)} MB`;
}

export default function CustomerDocuments() {
  const fileInputRef = useRef<HTMLInputElement>(null);

  const [state, setState] = useState<DocumentsState>({
    status: "loading",
  });

  const [isUploading, setIsUploading] = useState(false);
  const [busyBlobName, setBusyBlobName] = useState<string | null>(null);
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();

    async function loadDocuments() {
      try {
        const documents = await getMyDocuments(controller.signal);

        if (!controller.signal.aborted) {
          setState({ status: "loaded", documents });
        }
      } catch (err) {
        if (!controller.signal.aborted) {
          setState({
            status: "error",
            message: getApiErrorMessage(err, "Failed to load documents."),
          });
        }
      }
    }

    void loadDocuments();

    return () => controller.abort();
  }, []);

  async function handleUpload(event: React.ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0];

    if (!file) return;

    setMessage(null);
    setError(null);

    const extension = file.name
      .substring(file.name.lastIndexOf("."))
      .toLowerCase();

    if (!ALLOWED_EXTENSIONS.includes(extension)) {
      setError("Only PDF, JPG, JPEG and PNG files are allowed.");
      event.target.value = "";
      return;
    }

    if (file.size === 0) {
      setError("The selected file is empty.");
      event.target.value = "";
      return;
    }

    if (file.size > MAX_FILE_SIZE) {
      setError("Maximum file size is 10 MB.");
      event.target.value = "";
      return;
    }

    setIsUploading(true);

    try {
      const uploadedDocument = await uploadDocument(file);

      setState((current) => ({
        status: "loaded",
        documents: [
          uploadedDocument,
          ...(current.status === "loaded" ? current.documents : []),
        ],
      }));

      setMessage("Document uploaded successfully.");
    } catch (err) {
      setError(getApiErrorMessage(err, "Failed to upload document."));
    } finally {
      setIsUploading(false);
      event.target.value = "";
    }
  }

  async function handleDownload(document: DocumentResponse) {
    setBusyBlobName(document.blobName);
    setError(null);
    setMessage(null);

    try {
      const blob = await downloadDocument(document.blobName);
      const url = URL.createObjectURL(blob);

      const link = window.document.createElement("a");
      link.href = url;
      link.download = document.fileName;

      window.document.body.appendChild(link);
      link.click();
      link.remove();

      URL.revokeObjectURL(url);

      setMessage("Document downloaded successfully.");
    } catch (err) {
      setError(getApiErrorMessage(err, "Failed to download document."));
    } finally {
      setBusyBlobName(null);
    }
  }

  async function handleDelete(document: DocumentResponse) {
    const confirmed = window.confirm(
      `Are you sure you want to delete "${document.fileName}"?`,
    );

    if (!confirmed) return;

    setBusyBlobName(document.blobName);
    setError(null);
    setMessage(null);

    try {
      await deleteDocument(document.blobName);

      setState((current) => ({
        status: "loaded",
        documents:
          current.status === "loaded"
            ? current.documents.filter(
                (item) => item.blobName !== document.blobName,
              )
            : [],
      }));

      setMessage("Document deleted successfully.");
    } catch (err) {
      setError(getApiErrorMessage(err, "Failed to delete document."));
    } finally {
      setBusyBlobName(null);
    }
  }

  return (
    <section className="rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
      <div className="flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
        <div>
          <h2 className="text-lg font-semibold text-slate-900">My Documents</h2>
          <p className="mt-1 text-sm text-slate-500">
            Upload and manage your personal bank documents.
          </p>
        </div>

        <div>
          <input
            ref={fileInputRef}
            type="file"
            accept=".pdf,.jpg,.jpeg,.png"
            onChange={handleUpload}
            disabled={isUploading}
            className="hidden"
          />

          <button
            type="button"
            onClick={() => fileInputRef.current?.click()}
            disabled={isUploading}
            className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50"
          >
            {isUploading ? "Uploading..." : "Upload Document"}
          </button>
        </div>
      </div>

      {message && (
        <p className="mt-4 rounded-lg bg-green-50 p-3 text-sm text-green-700">
          {message}
        </p>
      )}

      {error && (
        <p
          role="alert"
          className="mt-4 rounded-lg bg-red-50 p-3 text-sm text-red-700"
        >
          {error}
        </p>
      )}

      {state.status === "loading" && (
        <p className="mt-6 text-sm text-slate-500">Loading your documents...</p>
      )}

      {state.status === "error" && (
        <p role="alert" className="mt-6 text-sm text-red-600">
          {state.message}
        </p>
      )}

      {state.status === "loaded" && (
        <div className="mt-6">
          {state.documents.length === 0 ? (
            <div className="rounded-lg border border-dashed border-slate-300 p-8 text-center">
              <p className="font-medium text-slate-700">
                No documents uploaded yet
              </p>
              <p className="mt-1 text-sm text-slate-500">
                Upload a PDF, JPG or PNG file to get started.
              </p>
            </div>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="border-b border-slate-200 text-slate-500">
                  <tr>
                    <th className="py-3 pr-4 font-medium">File name</th>
                    <th className="py-3 pr-4 font-medium">Size</th>
                    <th className="py-3 pr-4 font-medium">Uploaded</th>
                    <th className="py-3 text-right font-medium">Actions</th>
                  </tr>
                </thead>

                <tbody className="divide-y divide-slate-100">
                  {state.documents.map((document) => {
                    const isBusy = busyBlobName === document.blobName;

                    return (
                      <tr key={document.blobName}>
                        <td className="py-4 pr-4 font-medium text-slate-800">
                          <span className="break-all">{document.fileName}</span>
                        </td>

                        <td className="py-4 pr-4 text-slate-600">
                          {formatFileSize(document.fileSize)}
                        </td>

                        <td className="py-4 pr-4 text-slate-600">
                          {formatDate(document.uploadedAt)}
                        </td>

                        <td className="py-4 text-right">
                          <div className="flex justify-end gap-3">
                            <button
                              type="button"
                              onClick={() => handleDownload(document)}
                              disabled={isBusy}
                              className="font-medium text-blue-600 hover:text-blue-800 disabled:opacity-50"
                            >
                              Download
                            </button>

                            <button
                              type="button"
                              onClick={() => handleDelete(document)}
                              disabled={isBusy}
                              className="font-medium text-red-600 hover:text-red-800 disabled:opacity-50"
                            >
                              Delete
                            </button>
                          </div>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}
    </section>
  );
}
