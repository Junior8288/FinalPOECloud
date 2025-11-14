using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using Azure.Data.Tables;
using Azure.Storage.Blobs;
using Azure.Storage.Queues.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.WebUtilities;
using System.Net;

namespace AzureQueue;

public class Function1
{
    private readonly ILogger<Function1> _logger;
    private readonly TableClient _tableClient;
    private readonly BlobContainerClient _blobContainerClient;

    public Function1(ILogger<Function1> logger)
    {
        _logger = logger;

        var connectionString = Environment.GetEnvironmentVariable("AZURE_STORAGE_CONNECTION_STRING");
        if (string.IsNullOrEmpty(connectionString))
            throw new InvalidOperationException("AZURE_STORAGE_CONNECTION_STRING environment variable not set.");

        var serviceClient = new TableServiceClient(connectionString);
        _tableClient = serviceClient.GetTableClient("customer");

        _blobContainerClient = new BlobContainerClient(connectionString, "images");
        _blobContainerClient.CreateIfNotExists(Azure.Storage.Blobs.Models.PublicAccessType.Blob);
    }

    [Function(nameof(QueueSender))]
    public async Task QueueSender([QueueTrigger("people-trigger")] QueueMessage message)
    {
        await _tableClient.CreateIfNotExistsAsync();

        var customer = JsonSerializer.Deserialize<CustomerEntity>(message.MessageText);
        if (customer == null)
        {
            _logger.LogError("Failed to deserialize message: {messageText}", message.MessageText);
            return;
        }

        customer.RowKey = Guid.NewGuid().ToString();
        customer.PartitionKey = "Customer";

        _logger.LogInformation($"Saving entity with rowkey: {customer.RowKey}");
        await _tableClient.AddEntityAsync(customer);
    }

    [Function(nameof(GetPeople))]
    public async Task<HttpResponseData> GetPeople([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "Customers")] HttpRequestData req)
    {
        var response = req.CreateResponse(HttpStatusCode.OK);
        try
        {
            var people = new List<CustomerEntity>();
            await foreach (var p in _tableClient.QueryAsync<CustomerEntity>("PartitionKey eq 'Customer'"))
            {
                people.Add(p);
            }

            await response.WriteAsJsonAsync(people);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error retrieving people: {ex.Message}");
            response = req.CreateResponse(HttpStatusCode.InternalServerError);
            await response.WriteStringAsync("Error retrieving people.");
        }

        return response;
    }

    [Function(nameof(UploadImage))]
    public async Task<HttpResponseData> UploadImage([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "upload")] HttpRequestData req)
    {
        var newCustomer = new CustomerEntity();
        string? uploadedImageUrls = null;

        var contentType = req.Headers.GetValues("Content-Type").FirstOrDefault();
        if (string.IsNullOrEmpty(contentType) || !contentType.Contains("boundary="))
            return req.CreateResponse(HttpStatusCode.BadRequest);

        var boundary = contentType.Split("boundary=")[1];
        var reader = new MultipartReader(boundary, req.Body);
        var section = await reader.ReadNextSectionAsync();

        while (section != null)
        {
            var contentDisposition = section.Headers["Content-Disposition"].ToString();
            var name = contentDisposition.Split(';').FirstOrDefault(x => x.Trim().StartsWith("name="))?.Split('=')[1].Trim('"');

            if (name == "Name" || name == "Email")
            {
                var value = await new StreamReader(section.Body).ReadToEndAsync();
                if (name == "Name") newCustomer.Name = value;
                if (name == "Email") newCustomer.Email = value;
            }
            else if (name == "Image")
            {
                var fileName = contentDisposition.Split(';').FirstOrDefault(x => x.Trim().StartsWith("filename="))?.Split('=')[1].Trim('"');
                var uniqueFileName = $"{Guid.NewGuid()}-{Path.GetFileName(fileName)}";
                var blobClient = _blobContainerClient.GetBlobClient(uniqueFileName);
                await blobClient.UploadAsync(section.Body, true);
                uploadedImageUrls = blobClient.Uri.ToString();
            }

            section = await reader.ReadNextSectionAsync();
        }

        if (string.IsNullOrEmpty(newCustomer.Name) || string.IsNullOrEmpty(newCustomer.Email) || string.IsNullOrEmpty(uploadedImageUrls))
            return req.CreateResponse(HttpStatusCode.BadRequest);

        newCustomer.PartitionKey = "Customer";
        newCustomer.RowKey = Guid.NewGuid().ToString();
        newCustomer.Images = uploadedImageUrls;

        await _tableClient.AddEntityAsync(newCustomer);
        _logger.LogInformation($"Saved entity with rowkey: {newCustomer.RowKey}");

        return req.CreateResponse(HttpStatusCode.Created);
    }
}
