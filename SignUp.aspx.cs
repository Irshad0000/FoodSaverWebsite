using System;
using System.Data.SqlClient;
using System.Web.UI;

namespace FoodSaver
{
    public partial class SignUp : Page
    {
        protected void cvPwdLength_ServerValidate(object source, System.Web.UI.WebControls.ServerValidateEventArgs args)
        {
            args.IsValid = !string.IsNullOrEmpty(args.Value) && args.Value.Length >= 6;
        }
        protected void btnSignUp_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            var exists = DbHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM Users WHERE Email=@e",
                new SqlParameter("@e", txtEmail.Text.Trim()));
            if (Convert.ToInt32(exists) > 0)
            {
                lblMsg.Text = "Email already registered.";
                return;
            }

            DbHelper.ExecuteNonQuery(@"
                SET XACT_ABORT ON;
                BEGIN TRY
                  BEGIN TRANSACTION;
                INSERT INTO Users (Email, Password, Role)
                VALUES (@e, @pw, @r);

                INSERT INTO Profiles (UserId, FullName, Phone)
                VALUES (CONVERT(INT, SCOPE_IDENTITY()), @n, @p);
                  COMMIT TRANSACTION;
                END TRY
                BEGIN CATCH
                  IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                  THROW;
                END CATCH",
                new SqlParameter("@n", txtName.Text.Trim()),
                new SqlParameter("@e", txtEmail.Text.Trim()),
                new SqlParameter("@p", txtPhone.Text.Trim()),
                new SqlParameter("@pw", PasswordHasher.Hash(txtPwd.Text)),
                new SqlParameter("@r", ddlRole.SelectedValue));

            Response.Redirect("Login.aspx");
        }
    }
}