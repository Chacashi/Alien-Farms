using System;
using AlienFarms.Networking.Account.Desktop;
using NUnit.Framework;

namespace AlienFarms.Networking.Tests.Account
{
    public sealed class DesktopOAuthTests
    {
        [Test]
        public void ChallengeMatchesRfc7636AppendixB()
        {
            const string verifier = "dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk";
            Assert.That(OAuthPkce.ChallengeS256(verifier), Is.EqualTo("E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM"));
        }

        [Test]
        public void RandomValuesUseUnpaddedBase64Url()
        {
            Assert.That(OAuthPkce.CreateVerifier(), Does.Match("^[A-Za-z0-9_-]{43}$"));
            Assert.That(OAuthPkce.CreateState(), Does.Match("^[A-Za-z0-9_-]{22}$"));
        }

        [Test]
        public void AuthorizationUrlPreservesExistingQueryAndEscapesOAuthParameters()
        {
            var uri = new Uri(GoogleAuthorizationUrlBuilder.Build("https://example.test/auth?extra=1",
                "client+id", "http://127.0.0.1:1234/", "openid email", "select_account", "challenge", "state&value"));
            Assert.That(uri.Query.Split('?','&'), Is.EquivalentTo(new[]
            {
                "", "extra=1", "response_type=code", "code_challenge_method=S256", "client_id=client%2Bid",
                "redirect_uri=http%3A%2F%2F127.0.0.1%3A1234%2F", "scope=openid%20email",
                "code_challenge=challenge", "state=state%26value", "prompt=select_account"
            }));
        }

        [Test]
        public void TokenRequestEscapesEachFormValue()
        {
            string body = GoogleTokenRequestBuilder.Build("code&=+", "client id", "secret+",
                "http://127.0.0.1:1234/", "test_verifier");
            Assert.That(body.Split('&'), Is.EquivalentTo(new[]
            {
                "grant_type=authorization_code", "code=code%26%3D%2B", "client_id=client%20id",
                "client_secret=secret%2B", "redirect_uri=http%3A%2F%2F127.0.0.1%3A1234%2F",
                "code_verifier=test_verifier"
            }));
        }

        [Test]
        public void CallbackDecodesEscapesAndPlus()
        {
            Assert.That(LoopbackRequestParser.TryParse("GET /?code=a%2Bb+c&state=x%26y HTTP/1.1", out var callback), Is.True);
            Assert.That(callback.Code, Is.EqualTo("a+b c"));
            Assert.That(callback.State, Is.EqualTo("x&y"));
            Assert.That(callback.Error, Is.Null);
        }

        [Test]
        public void CallbackCanReportAccessDenied()
        {
            Assert.That(LoopbackRequestParser.TryParse("GET /?error=access_denied&state=s HTTP/1.1", out var callback), Is.True);
            Assert.That(callback.Error, Is.EqualTo("access_denied"));
            Assert.That(callback.Code, Is.Null);
        }

        [TestCase("GET /favicon.ico HTTP/1.1")]
        [TestCase("GET /other?code=a HTTP/1.1")]
        [TestCase("POST /?code=a HTTP/1.1")]
        [TestCase("GET /?code=a")]
        [TestCase("GET /?code=a&code=b HTTP/1.1")]
        public void InvalidCallbackIsRejected(string requestLine)
        {
            Assert.That(LoopbackRequestParser.TryParse(requestLine, out _), Is.False);
        }
    }
}
