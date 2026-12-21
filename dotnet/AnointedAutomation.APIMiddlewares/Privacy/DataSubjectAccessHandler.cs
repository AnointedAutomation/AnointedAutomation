// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace AnointedAutomation.APIMiddleware.Privacy
{
    /// <summary>Returns a subject's own export from a host-authorized, tenant-scoped data source.</summary>
    public static class DataSubjectAccessHandler
    {
        /// <summary>
        /// Serve a private access request after the host's authorization policy succeeds. Requires a single
        /// authenticated identity with one issuer-qualified sub claim. No request parameter selects the subject.
        /// </summary>
        /// <typeparam name="T">A response DTO containing only fields the subject is authorized to see.</typeparam>
        /// <param name="context">The current authenticated HTTP request.</param>
        /// <param name="export">Read by issuer and subject within the authorized tenant. Return null to deny access.</param>
        /// <param name="timeout">A positive, finite time budget for the asynchronous export.</param>
        /// <returns>JSON on success, 401 without authentication or 403 for ambiguous identity or denied access.</returns>
        public static async Task<IResult> HandleAsync<T>(
            HttpContext context,
            Func<string, string, CancellationToken, Task<T?>> export,
            TimeSpan timeout) where T : class
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(export);
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeout, TimeSpan.Zero);
            context.Response.Headers.CacheControl = "private, no-store";
            ClaimsIdentity[] identities = context.User.Identities.Where(identity => identity.IsAuthenticated).Take(2).ToArray();
            if (identities.Length == 0)
            {
                return Results.Unauthorized();
            }
            if (identities.Length != 1)
            {
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            }

            Claim[] subjects = identities[0].FindAll("sub").Take(2).ToArray();
            if (subjects.Length != 1 || !IsQualified(subjects[0]))
            {
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            }

            using CancellationTokenSource budget = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
            budget.CancelAfter(timeout);
            budget.Token.ThrowIfCancellationRequested();
            T? response = await export(subjects[0].Issuer, subjects[0].Value, budget.Token)
                .WaitAsync(budget.Token).ConfigureAwait(false);
            budget.Token.ThrowIfCancellationRequested();
            if (response == null)
            {
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            }
            return Results.Json(response);
        }

        private static bool IsQualified(Claim subject)
        {
            return !string.IsNullOrWhiteSpace(subject.Value)
                && !string.IsNullOrWhiteSpace(subject.Issuer)
                && !string.Equals(subject.Issuer, ClaimsIdentity.DefaultIssuer, StringComparison.OrdinalIgnoreCase);
        }
    }
}
