using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace FoodSaver
{
    public partial class ForgotPassword : Page
    {
        protected Panel pnlRequest;
        protected Panel pnlVerify;
        protected Panel pnlReset;
        protected TextBox txtOtp;
        protected Button btnVerify;
        protected Button btnRestart;
        protected TextBox txtResetPassword;
        protected TextBox txtConfirmPassword;
        protected Button btnReset;

        protected void Page_Load(object sender, EventArgs e)
        {
            var stage = Convert.ToString(Session["PasswordResetStage"]);
            ShowStage(stage);
            if (stage == "Reset" && !IsVerifiedResetValid())
            {
                Session.Remove("PasswordResetUserId");
                Session["PasswordResetStage"] = "Request";
                ShowStage("Request");
                ShowMessage("Your verification has expired. Request a new code to continue.", false);
            }
        }

        protected void btnSend_Click(object sender, EventArgs e)
        {
            var email = txtEmail.Text.Trim();
            if (string.IsNullOrWhiteSpace(email))
            {
                ShowMessage("Please enter your email address.", false);
                return;
            }

            MailAddress parsedEmail;
            try
            {
                parsedEmail = new MailAddress(email);
            }
            catch (FormatException)
            {
                ShowMessage("Please enter a valid email address.", false);
                return;
            }

            email = parsedEmail.Address;

            var userIdValue = DbHelper.ExecuteScalar(
                "SELECT Id FROM dbo.Users WHERE Email=@e AND IsActive=1",
                new SqlParameter("@e", email));

            if (userIdValue != null && userIdValue != DBNull.Value)
            {
                EnsureResetTokenTable();
                var userId = Convert.ToInt32(userIdValue);
                var otp = CreateOtp();
                var otpHash = HashOtp(otp, userId);

                DbHelper.ExecuteNonQuery(@"
                    SET XACT_ABORT ON;
                    BEGIN TRANSACTION;
                    UPDATE dbo.PasswordResetTokens WITH (UPDLOCK, SERIALIZABLE)
                    SET TokenHash=@tokenHash, ExpiresAtUtc=DATEADD(SECOND, 120, SYSUTCDATETIME()),
                        UsedAtUtc=NULL, VerifiedAtUtc=NULL,
                        CreatedAtUtc=SYSUTCDATETIME()
                    WHERE UserId=@userId;

                    IF @@ROWCOUNT = 0
                        INSERT INTO dbo.PasswordResetTokens (UserId, TokenHash, ExpiresAtUtc, VerifiedAtUtc)
                        VALUES (@userId, @tokenHash, DATEADD(SECOND, 120, SYSUTCDATETIME()), NULL);
                    COMMIT TRANSACTION;",
                    new SqlParameter("@userId", userId),
                    new SqlParameter("@tokenHash", SqlDbType.Binary, 32) { Value = otpHash });

                try
                {
                    var from = ConfigurationManager.AppSettings["PasswordResetFrom"];
                    using (var message = new MailMessage(new MailAddress(from), parsedEmail))
                    {
                        message.Subject = "Your FoodSaver password reset code";
                        message.Body = "Your FoodSaver password reset verification code is: " + otp +
                                       "\r\n\r\nThis code expires in 2 minutes.\r\n\r\n" +
                                       "If you did not request this, you can ignore this email.";

                        using (var smtp = new SmtpClient())
                            smtp.Send(message);
                    }
                    Session["PasswordResetUserId"] = userId;
                    Session["PasswordResetStage"] = "Verify";
                    ShowStage("Verify");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("FoodSaver password reset email could not be sent: {0}", ex);
                    DbHelper.ExecuteNonQuery(@"
                        UPDATE dbo.PasswordResetTokens
                        SET UsedAtUtc=SYSUTCDATETIME()
                        WHERE UserId=@userId AND TokenHash=@tokenHash AND UsedAtUtc IS NULL",
                        new SqlParameter("@userId", userId),
                        new SqlParameter("@tokenHash", SqlDbType.Binary, 32) { Value = otpHash });
                    Session.Remove("PasswordResetUserId");
                    Session.Remove("PasswordResetStage");
                }
            }
            else
            {
                Session.Remove("PasswordResetUserId");
                Session.Remove("PasswordResetStage");
            }

            ShowMessage("If an active account exists for that email, reset instructions will be sent.", true);
        }

        protected void btnVerify_Click(object sender, EventArgs e)
        {
            var otp = txtOtp.Text.Trim();
            if (otp.Length != 6 || !IsSixDigitOtp(otp))
            {
                ShowStage("Verify");
                ShowMessage("Enter the six-digit code from your email.", false);
                return;
            }

            if (Session["PasswordResetUserId"] == null)
            {
                ShowStage("Request");
                ShowMessage("Request a new verification code to continue.", false);
                return;
            }

            var userId = Convert.ToInt32(Session["PasswordResetUserId"]);
            EnsureResetTokenTable();
            var verified = DbHelper.ExecuteNonQuery(@"
                UPDATE dbo.PasswordResetTokens
                SET VerifiedAtUtc=SYSUTCDATETIME(),
                    ExpiresAtUtc=DATEADD(MINUTE, 10, SYSUTCDATETIME())
                WHERE UserId=@userId
                  AND TokenHash=@tokenHash
                  AND ExpiresAtUtc > SYSUTCDATETIME()
                  AND CreatedAtUtc > DATEADD(SECOND, -120, SYSUTCDATETIME())
                  AND VerifiedAtUtc IS NULL
                  AND UsedAtUtc IS NULL",
                new SqlParameter("@userId", userId),
                new SqlParameter("@tokenHash", SqlDbType.Binary, 32) { Value = HashOtp(otp, userId) });

            if (verified != 1)
            {
                ShowStage("Verify");
                ShowMessage("That code is incorrect or has expired. Request a new code and try again.", false);
                return;
            }

            Session["PasswordResetStage"] = "Reset";
            ShowStage("Reset");
            ShowMessage("Your email is verified. Choose a new password.", true);
        }

        protected void btnRestart_Click(object sender, EventArgs e)
        {
            Session.Remove("PasswordResetUserId");
            Session["PasswordResetStage"] = "Request";
            ShowStage("Request");
            ShowMessage("Enter your registered email address to request a new code.", true);
        }

        protected void btnReset_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtResetPassword.Text) || txtResetPassword.Text.Length < 6)
            {
                ShowMessage("Password must be at least 6 characters.", false);
                return;
            }

            if (txtResetPassword.Text != txtConfirmPassword.Text)
            {
                ShowMessage("The passwords do not match.", false);
                return;
            }

            if (Session["PasswordResetUserId"] == null ||
                Convert.ToString(Session["PasswordResetStage"]) != "Reset")
            {
                ShowStage("Request");
                ShowMessage("Verify your email before resetting your password.", false);
                return;
            }

            EnsureResetTokenTable();
            var userId = Convert.ToInt32(Session["PasswordResetUserId"]);
            var result = DbHelper.ExecuteScalar(@"
                SET XACT_ABORT ON;
                BEGIN TRANSACTION;
                DECLARE @Changed BIT = 0;

                IF EXISTS (
                    SELECT 1
                    FROM dbo.PasswordResetTokens WITH (UPDLOCK, ROWLOCK)
                    WHERE UserId = @userId
                  AND VerifiedAtUtc IS NOT NULL
                  AND ExpiresAtUtc > SYSUTCDATETIME()
                  AND UsedAtUtc IS NULL)
                BEGIN
                    UPDATE dbo.Users
                    SET Password = @password
                    WHERE Id = @userId;

                    IF @@ROWCOUNT = 1
                    BEGIN
                        UPDATE dbo.PasswordResetTokens
                        SET UsedAtUtc = SYSUTCDATETIME()
                        WHERE UserId = @userId AND VerifiedAtUtc IS NOT NULL AND UsedAtUtc IS NULL;
                        SET @Changed = 1;
                    END
                END

                COMMIT TRANSACTION;
                SELECT CAST(@Changed AS INT);",
                new SqlParameter("@userId", userId),
                new SqlParameter("@password", PasswordHasher.Hash(txtResetPassword.Text)));

            if (Convert.ToInt32(result) != 1)
            {
                Session.Remove("PasswordResetUserId");
                Session.Remove("PasswordResetStage");
                ShowStage("Request");
                ShowMessage("Your verification has expired. Request a new code to continue.", false);
                return;
            }

            Session.Remove("PasswordResetUserId");
            Session.Remove("PasswordResetStage");
            ShowStage("Request");
            ShowMessage("Your password has been reset. You can now sign in.", true);
        }

        private bool IsVerifiedResetValid()
        {
            if (Session["PasswordResetUserId"] == null)
                return false;

            var count = DbHelper.ExecuteScalar(@"
                SELECT COUNT(*)
                FROM dbo.PasswordResetTokens
                WHERE UserId = @userId
                  AND VerifiedAtUtc IS NOT NULL
                  AND ExpiresAtUtc > SYSUTCDATETIME()
                  AND UsedAtUtc IS NULL",
                new SqlParameter("@userId", Convert.ToInt32(Session["PasswordResetUserId"])));

            return Convert.ToInt32(count) == 1;
        }

        private void EnsureResetTokenTable()
        {
            DbHelper.ExecuteNonQuery(@"
                IF OBJECT_ID(N'dbo.PasswordResetTokens', N'U') IS NULL
                BEGIN
                    BEGIN TRY
                        CREATE TABLE dbo.PasswordResetTokens
                        (
                            UserId INT NOT NULL CONSTRAINT PK_PasswordResetTokens PRIMARY KEY,
                            TokenHash BINARY(32) NOT NULL CONSTRAINT UQ_PasswordResetTokens_TokenHash UNIQUE,
                            ExpiresAtUtc DATETIME2(0) NOT NULL,
                            UsedAtUtc DATETIME2(0) NULL,
                            VerifiedAtUtc DATETIME2(0) NULL,
                            CreatedAtUtc DATETIME2(0) NOT NULL
                                CONSTRAINT DF_PasswordResetTokens_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
                            CONSTRAINT FK_PasswordResetTokens_Users FOREIGN KEY (UserId)
                                REFERENCES dbo.Users(Id) ON DELETE CASCADE
                        );
                    END TRY
                    BEGIN CATCH
                        IF OBJECT_ID(N'dbo.PasswordResetTokens', N'U') IS NULL
                            THROW;
                    END CATCH
                END;

                IF COL_LENGTH(N'dbo.PasswordResetTokens', N'VerifiedAtUtc') IS NULL
                    ALTER TABLE dbo.PasswordResetTokens ADD VerifiedAtUtc DATETIME2(0) NULL;");
        }

        private static string CreateOtp()
        {
            var bytes = new byte[4];
            using (var random = RandomNumberGenerator.Create())
                random.GetBytes(bytes);

            return (100000 + (BitConverter.ToUInt32(bytes, 0) % 900000)).ToString(CultureInfo.InvariantCulture);
        }

        private static byte[] HashOtp(string otp, int userId)
        {
            using (var sha = SHA256.Create())
                return sha.ComputeHash(Encoding.UTF8.GetBytes(userId.ToString(CultureInfo.InvariantCulture) + ":" + otp));
        }

        private static bool IsSixDigitOtp(string otp)
        {
            for (var i = 0; i < otp.Length; i++)
            {
                if (otp[i] < '0' || otp[i] > '9')
                    return false;
            }

            return true;
        }

        private void ShowStage(string stage)
        {
            pnlRequest.Visible = stage != "Verify" && stage != "Reset";
            pnlVerify.Visible = stage == "Verify";
            pnlReset.Visible = stage == "Reset";
        }

        private void ShowMessage(string message, bool success)
        {
            lblMsg.CssClass = success ? "text-success d-block mb-2" : "text-danger d-block mb-2";
            lblMsg.Text = message;
        }
    }

    internal static class PasswordHasher
    {
        private const int Iterations = 150000;
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const string FormatName = "PBKDF2-SHA256";

        public static string Hash(string password)
        {
            var salt = new byte[SaltSize];
            using (var random = RandomNumberGenerator.Create())
                random.GetBytes(salt);

            byte[] hash;
            using (var derive = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
                hash = derive.GetBytes(HashSize);

            return string.Join("$", FormatName, Iterations.ToString(CultureInfo.InvariantCulture),
                Convert.ToBase64String(salt), Convert.ToBase64String(hash));
        }

        public static bool IsHashed(string storedPassword)
        {
            return !string.IsNullOrEmpty(storedPassword) &&
                   storedPassword.StartsWith(FormatName + "$", StringComparison.Ordinal);
        }

        public static bool Verify(string password, string storedPassword)
        {
            if (string.IsNullOrEmpty(storedPassword))
                return false;

            if (!IsHashed(storedPassword))
                return string.Equals(password, storedPassword, StringComparison.Ordinal);

            var parts = storedPassword.Split('$');
            if (parts.Length != 4 || parts[0] != FormatName)
                return false;

            int iterations;
            byte[] salt;
            byte[] expectedHash;
            if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out iterations) ||
                iterations < 10000 || iterations > 1000000)
                return false;

            try
            {
                salt = Convert.FromBase64String(parts[2]);
                expectedHash = Convert.FromBase64String(parts[3]);
            }
            catch (FormatException)
            {
                return false;
            }

            if (salt.Length < SaltSize || expectedHash.Length != HashSize)
                return false;

            byte[] actualHash;
            using (var derive = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
                actualHash = derive.GetBytes(HashSize);

            var difference = 0;
            for (var i = 0; i < expectedHash.Length; i++)
                difference |= expectedHash[i] ^ actualHash[i];

            return difference == 0;
        }
    }

}
