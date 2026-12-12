using System.Net;
using System.Text.Json;
using ExamStorySpoil.Models;
using RestSharp;
using RestSharp.Authenticators;

namespace ExamStorySpoil
{
    [TestFixture]
    public class StorySpoilTests
    {
        private RestClient client;
        private static string? createdStoryId;

        private const string BaseUrl = "http://144.91.123.158:100";
        private const string UserName = "valinceto";
        private const string Password = "123456";

        [OneTimeSetUp]
        public void Setup()
        {
            string jwtToken = GetJwtToken(UserName, Password);

            RestClientOptions options = new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(jwtToken)
            };

            client = new RestClient(options);
        }

        private string GetJwtToken(string userName, string password)
        {
            RestClient tempClient = new RestClient(BaseUrl);
            RestRequest request = new RestRequest("/api/User/Authentication", Method.Post);
            request.AddJsonBody(new { userName, password });

            RestResponse response = tempClient.Execute(request);

            if (response.StatusCode == HttpStatusCode.OK)
            {
                JsonElement content = JsonSerializer.Deserialize<JsonElement>(response.Content!);
                string? token = content.GetProperty("accessToken").GetString();

                if (string.IsNullOrWhiteSpace(token))
                {
                    throw new InvalidOperationException("Token not found in the response.");
                }

                return token;
            }

            throw new InvalidOperationException($"Failed to authenticate. Status code: {response.StatusCode}, Content: {response.Content}");
        }

        [Order(1)]
        [Test]
        public void CreateStory_WithRequiredFields_ShouldReturnCreated()
        {
            StoryDTO story = new StoryDTO
            {
                Title = "Test Story",
                Description = "Test story description",
                Url = ""
            };

            RestRequest request = new RestRequest("/api/Story/Create", Method.Post);
            request.AddJsonBody(story);

            RestResponse response = client.Execute(request);
            ApiResponseDTO? createResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(createResponse!.StoryId, Is.Not.Null.And.Not.Empty);
            Assert.That(createResponse.Msg, Is.EqualTo("Successfully created!"));

            createdStoryId = createResponse.StoryId;
        }

        [Order(2)]
        [Test]
        public void EditStory_ShouldReturnOk()
        {
            StoryDTO editedStory = new StoryDTO
            {
                Title = "Edited Story",
                Description = "Edited story description",
                Url = ""
            };

            RestRequest request = new RestRequest($"/api/Story/Edit/{createdStoryId}", Method.Put);
            request.AddJsonBody(editedStory);

            RestResponse response = client.Execute(request);
            ApiResponseDTO? editResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(editResponse!.Msg, Is.EqualTo("Successfully edited"));
        }

        [Order(3)]
        [Test]
        public void GetAllStories_ShouldReturnNonEmptyList()
        {
            RestRequest request = new RestRequest("/api/Story/All", Method.Get);

            RestResponse response = client.Execute(request);
            List<StoryDTO>? stories = JsonSerializer.Deserialize<List<StoryDTO>>(response.Content!);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(stories, Is.Not.Null.And.Not.Empty);
        }

        [Order(4)]
        [Test]
        public void DeleteStory_ShouldReturnOk()
        {
            RestRequest request = new RestRequest($"/api/Story/Delete/{createdStoryId}", Method.Delete);

            RestResponse response = client.Execute(request);
            ApiResponseDTO? deleteResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(deleteResponse!.Msg, Is.EqualTo("Deleted successfully!"));
        }

        [Order(5)]
        [Test]
        public void CreateStory_WithoutRequiredFields_ShouldReturnBadRequest()
        {
            StoryDTO story = new StoryDTO
            {
                Title = "",
                Description = ""
            };

            RestRequest request = new RestRequest("/api/Story/Create", Method.Post);
            request.AddJsonBody(story);

            RestResponse response = client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Order(6)]
        [Test]
        public void EditNonExistingStory_ShouldReturnNotFound()
        {
            string nonExistingStoryId = "123";
            StoryDTO editedStory = new StoryDTO
            {
                Title = "Non-existing Story",
                Description = "This story does not exist",
                Url = ""
            };

            RestRequest request = new RestRequest($"/api/Story/Edit/{nonExistingStoryId}", Method.Put);
            request.AddJsonBody(editedStory);

            RestResponse response = client.Execute(request);
            ApiResponseDTO? editResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(editResponse!.Msg, Does.Contain("No spoilers"));
        }

        [Order(7)]
        [Test]
        public void DeleteNonExistingStory_ShouldReturnBadRequest()
        {
            string nonExistingStoryId = "123";
            RestRequest request = new RestRequest($"/api/Story/Delete/{nonExistingStoryId}", Method.Delete);

            RestResponse response = client.Execute(request);
            ApiResponseDTO? deleteResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(deleteResponse!.Msg, Is.EqualTo("Unable to delete this story spoiler!"));
        }

        [OneTimeTearDown]
        public void TearDown()
        {
            client?.Dispose();
        }
    }
}
