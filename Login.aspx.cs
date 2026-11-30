using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;

namespace FoodSaver
{
    public partial class Login : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack && Session["UserId"] != null)
            {
                var role = Convert.ToString(Session["Role"]);
                Response.Redirect(role == "Admin" ? "AdminDashboard.aspx" : "Dashboard.aspx");
            }
        }

        protected void btnLogin_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            var dt = DbHelper.ExecuteQuery(
                @"SELECT TOP 1 u.Id, p.FullName, u.Role, u.Password
                  FROM Users u
                  INNER JOIN Profiles p ON p.UserId = u.Id
                  WHERE u.Email=@e",
                new SqlParameter("@e", txtEmail.Text.Trim()));

            if (dt.Rows.Count == 0 || !PasswordHasher.Verify(
                    txtPwd.Text, Convert.ToString(dt.Rows[0]["Password"])))
            {
                lblMsg.Text = "Invalid email or password.";
                return;
            }

            var row = dt.Rows[0];
            var storedPassword = Convert.ToString(row["Password"]);
            if (!PasswordHasher.IsHashed(storedPassword))
            {
                DbHelper.ExecuteNonQuery("UPDATE Users SET Password=@p WHERE Id=@u",
                    new SqlParameter("@p", PasswordHasher.Hash(txtPwd.Text)),
                    new SqlParameter("@u", row["Id"]));
            }

            Session["UserId"] = row["Id"];
            Session["UserName"] = row["FullName"];
            Session["Role"] = row["Role"];

            var role = row["Role"].ToString();
            Response.Redirect(role == "Admin" ? "AdminDashboard.aspx" : "Dashboard.aspx");
        }
    }
}