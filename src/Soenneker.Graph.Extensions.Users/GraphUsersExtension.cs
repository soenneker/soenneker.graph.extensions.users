using Microsoft.Graph.Models;
using System;

namespace Soenneker.Graph.Extensions.Users;

/// <summary>
/// A collection of helpful GraphUser extension methods
/// </summary>
public static class GraphUsersExtension
{
    /// <summary>
    /// Extracts an email and name using Graph identity fields and display-name fallbacks.
    /// <para>When the user is loaded from Graph, select <c>mail</c>, <c>userPrincipalName</c>, <c>otherMails</c>, <c>identities</c>, <c>givenName</c>, <c>surname</c>, and <c>displayName</c>.</para>
    /// </summary>
    /// <param name="user">User for the get email and name operation.</param>
    /// <returns>The best available email, first name, and last name. Each value is nullable.</returns>
    public static (string? Email, string? FirstName, string? LastName) GetEmailAndName(this User user)
    {
        if (user is null)
            throw new ArgumentNullException(nameof(user));

        //--------------------------------------------------------
        // 1️⃣  Early-return: everything already populated
        //--------------------------------------------------------
        string? email = user.Mail;
        string? first = user.GivenName;
        string? last = user.Surname;
        if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(first) && !string.IsNullOrWhiteSpace(last))
            return (email.Trim(), first.Trim(), last.Trim());

        if (string.IsNullOrWhiteSpace(email))
        {
            email = user.UserPrincipalName;
            if (string.IsNullOrWhiteSpace(email))
                email = user.OtherMails?.Find(static mail => !string.IsNullOrWhiteSpace(mail));
        }

        if (string.IsNullOrWhiteSpace(email) && user.Identities is { } identities)
        {
            foreach (ObjectIdentity id in identities)
            {
                string? signInType = id.SignInType;
                if (string.Equals(signInType, "emailAddress", StringComparison.OrdinalIgnoreCase))
                {
                    string? address = id.IssuerAssignedId;
                    if (!string.IsNullOrWhiteSpace(address))
                    {
                        email = address;
                        break;
                    }
                }
                else if (string.Equals(signInType, "federated", StringComparison.OrdinalIgnoreCase))
                {
                    string? address = id.IssuerAssignedId;
                    if (address is not null && address.Contains('@'))
                        email = address;
                }
            }
        }

        //--------------------------------------------------------
        // 3️⃣  First / last names
        //--------------------------------------------------------
        if (string.IsNullOrWhiteSpace(first) || string.IsNullOrWhiteSpace(last))
        {
            string? dn = user.DisplayName;
            if (!string.IsNullOrWhiteSpace(dn))
            {
                ReadOnlySpan<char> span = dn.AsSpan().Trim();
                int firstSpace = span.IndexOf(' ');

                // Single-token displayName → treat as FirstName if missing
                if (firstSpace < 0)
                {
                    first = string.IsNullOrWhiteSpace(first) ? dn.Trim() : first;
                }
                else
                {
                    // “Mary Anne van der Woodsen” ↓
                    if (string.IsNullOrWhiteSpace(first))
                        first = span[..firstSpace].ToString();

                    if (string.IsNullOrWhiteSpace(last))
                        last = span[(span.LastIndexOf(' ') + 1)..].ToString();   // last token = last name
                }
            }
        }

        //--------------------------------------------------------
        // 4️⃣  Final tidy-up
        //--------------------------------------------------------
        return (email?.Trim(), first?.Trim(), last?.Trim());
    }
}
