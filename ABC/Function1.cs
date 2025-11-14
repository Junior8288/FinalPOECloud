using Azure.Data.Tables;
using Azure.Storage.Blobs;
using Azure.Storage.Queues.Models;
using AzureQueue;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace ABC_Retail_Function
{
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
                throw new InvalidOperationException("AZURE_STORAGE_CONNECTION_STRING environment variable is not set.");

            _tableClient = new TableClient(connectionString, "customer");
            _blobContainerClient = new BlobContainerClient(connectionString, "images");
            _blobContainerClient.CreateIfNotExists(Azure.Storage.Blobs.Models.PublicAccessType.Blob);
        }

        [Function("QueueSender")]
        public async Task QueueSender([QueueTrigger("people-trigger")] QueueMessage message)
        {
            await _tableClient.CreateIfNotExistsAsync();

            var customer = JsonSerializer.Deserialize<CustomerEntity>(message.MessageText);
            if (customer == null) return;

            customer.RowKey = Guid.NewGuid().ToString();
            customer.PartitionKey = "Customer";

            _logger.LogInformation($"Saving entity with RowKey: {customer.RowKey}");
            await _tableClient.AddEntityAsync(customer);
        }

        [Function("GetPeople")]
        public async Task<HttpResponseData> GetPeople([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "Customers")] HttpRequestData req)
        {
            var response = req.CreateResponse(System.Net.HttpStatusCode.OK);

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
                response = req.CreateResponse(System.Net.HttpStatusCode.InternalServerError);
                await response.WriteStringAsync("Error retrieving people.");
            }

            return response;
        }

        [Function("UploadImage")]
        public async Task<HttpResponseData> UploadImage([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "upload")] HttpRequestData req)
        {
            var newCustomer = new CustomerEntity();
            string? uploadedImageUrl = null;

            var boundary = req.Headers.GetValues("Content-Type").FirstOrDefault()?.Split("boundary=")?.Last();
            if (string.IsNullOrEmpty(boundary))
                return req.CreateResponse(System.Net.HttpStatusCode.BadRequest);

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
                    await blobClient.UploadAsync(section.Body, overwrite: true);
                    uploadedImageUrl = blobClient.Uri.ToString();
                }

                section = await reader.ReadNextSectionAsync();
            }

            if (string.IsNullOrEmpty(newCustomer.Name) || string.IsNullOrEmpty(newCustomer.Email) || string.IsNullOrEmpty(uploadedImageUrl))
                return req.CreateResponse(System.Net.HttpStatusCode.BadRequest);

            newCustomer.PartitionKey = "Customer";
            newCustomer.RowKey = Guid.NewGuid().ToString();
            newCustomer.Images = uploadedImageUrl;

            await _tableClient.AddEntityAsync(newCustomer);
            _logger.LogInformation($"Saved entity with RowKey: {newCustomer.RowKey}");

            return req.CreateResponse(System.Net.HttpStatusCode.Created);
        }
    }
}