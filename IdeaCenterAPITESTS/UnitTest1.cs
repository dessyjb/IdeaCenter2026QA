using IdeaCenterAPITESTS.Models;
using RestSharp;
using RestSharp.Authenticators;
using System;
using System.Net;
using System.Text.Json;


namespace IdeaCenterAPITESTS
{
   [TestFixture]
    public class Tests
    {
        private RestClient client;
        private static string? ideaId;

        private const string BaseUrl = "http://144.91.123.158:82/";
        private const string StaticToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJKd3RTZXJ2aWNlQWNjZXNzVG9rZW4iLCJqdGkiOiJkODlhNjJhMy1iNDU5LTQ4NzgtODBlYi1mYzlhZTBmMWMyZGEiLCJpYXQiOiIxMi8xMy8yMDI2IDIxOjM4OjM1IiwiVXNlcklkIjoiNzMxOWViMzQtZmFhOS00ZTA1LWNkM2YtMDhkZjU4YzI1ZTk1IiwiRW1haWwiOiJVc2VyUUEyMDI2QHNvZnR1bmkuY29tIiwiVXNlck5hbWUiOiJVc2VyUUEyMDI2IiwiZXhwIjoxNzk3MjE5NTE1LCJpc3MiOiJJZGVhQ2VudGVyX0FwcF9Tb2Z0VW5pIiwiYXVkIjoiSWRlYUNlbnRlcl9XZWJBUElfU29mdFVuaSJ9.aRIEm2OJ4bRsip3gPN-J7oOW7urww8ZTQ9yz4In_leA";

        private const string LoginEmail = "UserQA2026@softuni.com";
        private const string LoginPassword = "123412345";

        [OneTimeSetUp]
        public void Setup()
        {
            string jwtToken;
            if (!string.IsNullOrEmpty(StaticToken))
            {
                jwtToken = StaticToken;
            }
            else
            {

                jwtToken = GetJwtToken(LoginEmail, LoginPassword);
                }

            var options = new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(jwtToken)
            };
            this.client = new RestClient(options);
        }
        private string GetJwtToken(string email, string password)
        {
           var tempClient = new RestClient(BaseUrl);
           var request = new RestRequest("api/User/Authentication", Method.Post);
            request.AddJsonBody(new {
                Email = email,
                Password = password
            });
            var response = tempClient.Execute(request);
            if (response.StatusCode == HttpStatusCode.OK)
            {
                var content = JsonSerializer.Deserialize<JsonElement>(response.Content);
               
                var token = content.GetProperty("token").GetString();
           
          if (string.IsNullOrWhiteSpace(token))
                {
                    throw new InvalidOperationException("Token not found in the response.");
                }
                return token;
            }
            else
            {
                throw new InvalidOperationException($"Failed to get JWT token. Status code: {response.StatusCode}, Content: {response.Content}");
            }
        }

        [Test, Order(1)]
        public async Task CreateIdea()
        {
            var request = new RestRequest("api/Idea/Create", Method.Post);

            var idea = new IdeaDTO
            {
                Title = "My Test Idea",
                Description = "This is my test description."
            };

            request.AddJsonBody(idea);

            var response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            var result = JsonSerializer.Deserialize<ApiResponseDTO>(
                response.Content!);

            Assert.That(result?.Msg, Is.EqualTo("Successfully created!"));

            ideaId = result?.Id?.ToString();
        }

        [Test, Order(2)]
        public async Task GetAllIdeas()
        {
            var request = new RestRequest("api/Idea/All", Method.Get);

            var response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            var ideas = JsonSerializer.Deserialize<List<JsonElement>>(
                response.Content!);

            Assert.That(ideas, Is.Not.Null.And.Not.Empty);

            // Get the ID of the last idea
            ideaId = ideas!.Last().GetProperty("id").GetString();

            Assert.That(ideaId, Is.Not.Null.And.Not.Empty);
        }

        [Test, Order(3)]
        public async Task EditIdea()
        {
            Assert.That(ideaId, Is.Not.Null.And.Not.Empty);

            var request = new RestRequest("api/Idea/Edit", Method.Put);

            request.AddQueryParameter("ideaId", ideaId!);

            var updatedIdea = new IdeaDTO
            {
                Title = "Updated Test Idea",
                Description = "This is my updated description."
            };

            request.AddJsonBody(updatedIdea);

            var response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            var result = JsonSerializer.Deserialize<ApiResponseDTO>(
                response.Content!);

            Assert.That(result?.Msg, Is.EqualTo("Edited successfully"));
        }

        [Test, Order(4)]
        public async Task DeleteIdea()
        {
            Assert.That(ideaId, Is.Not.Null.And.Not.Empty);

            var request = new RestRequest("api/Idea/Delete", Method.Delete);

            request.AddQueryParameter("ideaId", ideaId!);

            var response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            Assert.That(response.Content,
                Does.Contain("The idea is deleted!"));
        }

        [Test, Order(5)]
        public async Task CreateIdeaWithoutRequiredFields()
        {
            var request = new RestRequest("api/Idea/Create", Method.Post);

            var idea = new IdeaDTO
            {
                Title = "",
                Description = ""
            };

            request.AddJsonBody(idea);

            var response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode,
                Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test, Order(6)]
        public async Task EditNonExistingIdea()
        {
            var request = new RestRequest("api/Idea/Edit", Method.Put);

            request.AddQueryParameter("ideaId", Guid.NewGuid().ToString());

            var idea = new IdeaDTO
            {
                Title = "Test Title",
                Description = "Test Description"
            };

            request.AddJsonBody(idea);

            var response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode,
                Is.EqualTo(HttpStatusCode.BadRequest));

            Assert.That(response.Content,
                Does.Contain("There is no such idea!"));
        }

        [Test, Order(7)]
        public async Task DeleteNonExistingIdea()
        {
            var request = new RestRequest("api/Idea/Delete", Method.Delete);

            request.AddQueryParameter("ideaId", Guid.NewGuid().ToString());

            var response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode,
                Is.EqualTo(HttpStatusCode.BadRequest));

            Assert.That(response.Content,
                Does.Contain("There is no such idea!"));
        }

        [OneTimeTearDown]
        public void TearDown()
        {
            this.client.Dispose();
        }
    }
}
