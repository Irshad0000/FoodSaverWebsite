//this is manage user.aspx.cs
using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace FoodSaver
{
    public partial class ManageUsers : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["UserId"] == null || Convert.ToString(Session["Role"]) != "Admin")
            {
                Response.Redirect("Login.aspx");
                return;
            }

            if (!IsPostBack) Bind();
        }

        protected void Filter_Changed(object sender, EventArgs e)
        {
            Bind();
        }

        private void Bind()
        {
            var search = txtSearch.Text.Trim();
            var role = ddlRoleFilter.SelectedValue;

            var sql = @"SELECT u.Id, p.FullName, u.Email, u.Role, u.IsActive, u.JoinedOn
                        FROM Users u
                        LEFT JOIN Profiles p ON p.UserId = u.Id
                        WHERE (@s = '' OR p.FullName LIKE '%' + @s + '%' OR u.Email LIKE '%' + @s + '%')
                          AND (@r = '' OR u.Role = @r)
                        ORDER BY u.JoinedOn DESC";

            var dt = DbHelper.ExecuteQuery(sql,
                new SqlParameter("@s", search),
                new SqlParameter("@r", role));

            if (dt.Rows.Count > 0)
            {
                rptUsers.DataSource = dt;
                rptUsers.DataBind();
                lblShowing.Text = "Showing " + dt.Rows.Count + " user" + (dt.Rows.Count == 1 ? "" : "s");
                lblNone.Visible = false;
            }
            else
            {
                lblNone.Visible = true;
                lblShowing.Text = "";
            }
        }

        protected void rptUsers_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "Toggle")
            {
                var id = Convert.ToInt32(e.CommandArgument);
                // Don't let admin disable themselves
                if (id == Convert.ToInt32(Session["UserId"]))
                {
                    lblMsg.CssClass = "d-block mb-3 text-danger";
                    lblMsg.Text = "You cannot disable your own admin account.";
                    return;
                }

                DbHelper.ExecuteNonQuery("UPDATE Users SET IsActive = CASE WHEN IsActive = 1 THEN 0 ELSE 1 END WHERE Id=@u",
                    new SqlParameter("@u", id));

                lblMsg.CssClass = "d-block mb-3 text-success";
                lblMsg.Text = "User status updated.";
                Bind();
            }
            else if (e.CommandName == "Delete")
            {
                var id = Convert.ToInt32(e.CommandArgument);

                if (id == Convert.ToInt32(Session["UserId"]))
                {
                    lblMsg.CssClass = "d-block mb-3 text-danger";
                    lblMsg.Text = "You cannot delete your own admin account.";
                    return;
                }

                try
                {
                    DeleteUser(id);
                    lblMsg.CssClass = "d-block mb-3 text-success";
                    lblMsg.Text = "User deleted successfully.";
                    Bind();
                }
                catch (Exception)
                {
                    lblMsg.CssClass = "d-block mb-3 text-danger";
                    lblMsg.Text = "Unable to delete this user. Please try again.";
                }
            }
        }

        private void DeleteUser(int userId)
        {
            var connectionString = ConfigurationManager
                .ConnectionStrings["FoodSaverDb"]
                .ConnectionString;

            using (var connection = new SqlConnection(connectionString))
            {
                connection.Open();

                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        DeleteRelatedRows(connection, transaction,
                            "DELETE FROM Notifications WHERE UserId=@u", userId);
                        DeleteRelatedRows(connection, transaction,
                            "DELETE FROM Requests WHERE RequestedByUserId=@u", userId);
                        DeleteRelatedRows(connection, transaction,
                            "DELETE FROM Donations WHERE DonorId=@u OR ClaimedByNGOId=@u", userId);
                        DeleteRelatedRows(connection, transaction,
                            "DELETE FROM Users WHERE Id=@u", userId);

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        private static void DeleteRelatedRows(SqlConnection connection,
            SqlTransaction transaction, string sql, int userId)
        {
            using (var command = new SqlCommand(sql, connection, transaction))
            {
                command.Parameters.AddWithValue("@u", userId);
                command.ExecuteNonQuery();
            }
        }
    }
}