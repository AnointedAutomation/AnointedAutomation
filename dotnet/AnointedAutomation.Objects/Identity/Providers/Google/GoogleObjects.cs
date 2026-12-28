// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
//Stewarded by Alexander Fields

using System;

namespace AnointedAutomation.Objects.Google
{
    /// <summary>
    /// Container class for Google API integration objects.
    /// </summary>
    public class GoogleObjects
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="GoogleObjects"/> class.
        /// </summary>
        public GoogleObjects()
        {

        }

        /// <summary>
        /// Initializes a new instance of the <see cref="GoogleObjects"/> class with specified properties.
        /// </summary>
        /// <param name="googleTokenInfo">Google token information.</param>
        /// <param name="userProfile">User's Google profile information.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="googleTokenInfo"/> or <paramref name="userProfile"/> is null. No blank object is
        /// substituted.
        /// </exception>
        public GoogleObjects(GoogleTokenInfo googleTokenInfo, UserProfile userProfile)
        {
            ArgumentNullException.ThrowIfNull(googleTokenInfo);
            ArgumentNullException.ThrowIfNull(userProfile);

            GoogleTokenInfo = googleTokenInfo;
            UserProfile = userProfile;
        }

        /// <summary>
        /// Gets or sets the Google token information.
        /// </summary>
        public GoogleTokenInfo? GoogleTokenInfo { get; set; }

        /// <summary>
        /// Gets or sets the user's Google profile information.
        /// </summary>
        public UserProfile? UserProfile { get; set; }
    }
}
