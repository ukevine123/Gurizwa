namespace Application.Interfaces
{
    /// <summary>
    /// Thrown when a user signs in correctly with a temporary password and must now choose a new one.
    /// </summary>
    public class PasswordResetRequiredException : Exception
    {
        public string Email { get; }
        public string Token { get; }

        public PasswordResetRequiredException(string email, string token)
            : base("A new password is required.")
        {
            Email = email;
            Token = token;
        }
    }
}
