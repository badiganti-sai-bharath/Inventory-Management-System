using System.Security.Cryptography;

namespace InventoryManagementSystem.Data.Services
{
    public class PasswordService
    {
        // =====================================================
        // HASH PASSWORD
        // =====================================================

        public string HashPassword(string password)
        {
            byte[] salt =
                RandomNumberGenerator.GetBytes(16);

            byte[] hash =
                Rfc2898DeriveBytes.Pbkdf2(
                    password,
                    salt,
                    100000,
                    HashAlgorithmName.SHA256,
                    32);

            return
                $"{Convert.ToBase64String(salt)}:" +
                $"{Convert.ToBase64String(hash)}";
        }

        // =====================================================
        // VERIFY PASSWORD
        //
        // password = password entered by user
        // passwordHash = hash stored in database
        // =====================================================

        public bool VerifyPassword(
            string password,
            string passwordHash)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(password) ||
                    string.IsNullOrWhiteSpace(passwordHash))
                {
                    return false;
                }

                string[] parts =
                    passwordHash.Split(':');

                if (parts.Length != 2)
                {
                    return false;
                }

                byte[] salt =
                    Convert.FromBase64String(parts[0]);

                byte[] storedHash =
                    Convert.FromBase64String(parts[1]);

                byte[] calculatedHash =
                    Rfc2898DeriveBytes.Pbkdf2(
                        password,
                        salt,
                        100000,
                        HashAlgorithmName.SHA256,
                        32);

                return CryptographicOperations
                    .FixedTimeEquals(
                        storedHash,
                        calculatedHash);
            }
            catch
            {
                return false;
            }
        }
    }
}