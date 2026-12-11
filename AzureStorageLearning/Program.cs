
using Azure.Storage.Blobs;

// 1. Connect to local Azurite
string connectionString = "UseDevelopmentStorage=true";

BlobServiceClient blobServiceClient =
    new BlobServiceClient(connectionString);

// 2. Get the existing container
string containerName = "bank-documents";

BlobContainerClient containerClient =
    blobServiceClient.GetBlobContainerClient(containerName);

// 3. Define the local Documents folder
string documentsFolder = Path.Combine(
    Directory.GetCurrentDirectory(),
    "Documents"
);

// 4. Upload all customer documents
string[] customerFolders = { "Customer1", "Customer2" };

foreach (string customerFolder in customerFolders)
{
    string customerPath = Path.Combine(
        documentsFolder,
        customerFolder
    );

    string[] files = Directory.GetFiles(customerPath);

    foreach (string filePath in files)
    {
        string fileName = Path.GetFileName(filePath);

        // Create a folder-like path in Blob Storage
        string blobName = $"customers/{customerFolder}/{fileName}";

        BlobClient blobClient =
            containerClient.GetBlobClient(blobName);

        await blobClient.UploadAsync(filePath, overwrite: true);

        Console.WriteLine($"Uploaded: {blobName}");
    }
}

// 5. List all uploaded documents
Console.WriteLine("\nDocuments stored in Blob Storage:");

await foreach (var blob in containerClient.GetBlobsAsync(
    Azure.Storage.Blobs.Models.BlobTraits.None,
    Azure.Storage.Blobs.Models.BlobStates.None,
    "customers/",
    CancellationToken.None))
{
    Console.WriteLine(blob.Name);
}
