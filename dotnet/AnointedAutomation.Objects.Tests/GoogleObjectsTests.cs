// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using AnointedAutomation.Objects.Account;
using AnointedAutomation.Objects.Google;
using MongoDB.Bson;
using Newtonsoft.Json;
using Xunit;

namespace AnointedAutomation.Objects.Tests
{
    public class GoogleObjectsTests
    {

        [Fact]
        public void GoogleTokenInfo_StoresExpiresInAsCamelCaseBsonElement()
        {
            GoogleTokenInfo token = new GoogleTokenInfo { expiresIn = 3599 };

            BsonDocument doc = token.ToBsonDocument();

            Assert.True(doc.Contains("expiresIn"));
            Assert.False(doc.Contains("expires_in"));
            Assert.Equal(3599L, doc["expiresIn"].AsInt64);
        }

        [Fact]
        public void GoogleTokenInfo_BindsGoogleExpiresInJsonToExpiresIn()
        {
            GoogleTokenInfo? token = JsonConvert.DeserializeObject<GoogleTokenInfo>("{\"expires_in\":3599}");

            Assert.NotNull(token);
            Assert.Equal(3599L, token.expiresIn);
            Assert.Contains("\"expires_in\":3599", JsonConvert.SerializeObject(token));
        }

        [Fact]
        public void GoogleTokenInfo_RoundTripsSubjectAndEmail()
        {
            GoogleTokenInfo token = new GoogleTokenInfo
            {
                sub = "google-123",
                email = "user@example.com",
                aud = "client-id"
            };

            string json = JsonConvert.SerializeObject(token);
            GoogleTokenInfo? restored = JsonConvert.DeserializeObject<GoogleTokenInfo>(json);
            Assert.NotNull(restored);

            Assert.Equal("google-123", restored.sub);
            Assert.Equal("user@example.com", restored.email);
            Assert.Equal("client-id", restored.aud);
        }
        [Fact]
        public void UserProfile_SerializesWithGoogleJsonPropertyNames()
        {
            UserProfile profile = new UserProfile
            {
                id = "google-123",
                email = "user@example.com",
                verifiedEmail = true,
                givenName = "Jane",
                familyName = "Doe",
                picture = "https://pic.example/x.png"
            };

            string json = JsonConvert.SerializeObject(profile);

            Assert.Contains("\"verified_email\":true", json);
            Assert.Contains("\"given_name\":\"Jane\"", json);
            Assert.Contains("\"family_name\":\"Doe\"", json);
        }

        [Fact]
        public void User_RoundTripsGoogleUnderSSO()
        {
            User user = new User
            {
                Email = "user@example.com",
                SSO = new SSO
                {
                    Google = new GoogleObjects(
                        new GoogleTokenInfo { sub = "google-123", email = "user@example.com" },
                        new UserProfile { id = "google-123", picture = "https://pic.example/x.png" })
                }
            };

            string json = JsonConvert.SerializeObject(user);
            User? restored = JsonConvert.DeserializeObject<User>(json);
            Assert.NotNull(restored);

            Assert.NotNull(restored.SSO);
            Assert.NotNull(restored.SSO.Google);
            Assert.NotNull(restored.SSO.Google.GoogleTokenInfo);
            Assert.Equal("google-123", restored.SSO.Google.GoogleTokenInfo.sub);
            Assert.NotNull(restored.SSO.Google.UserProfile);
            Assert.Equal("https://pic.example/x.png", restored.SSO.Google.UserProfile.picture);
        }

        [Fact]
        public void User_WithoutSSO_HasNullSSO()
        {
            User user = new User { Email = "plain@example.com" };

            Assert.Null(user.SSO);
        }
    }
}
