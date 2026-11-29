using System;
using System.Data.SqlClient;
using System.Web.UI;

namespace FoodSaver
{
    public partial class RequestFood : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["UserId"] == null)
            {
                Response.Redirect("Login.aspx");
                return;
            }

            if (!IsPostBack)
            {
                txtRequiredDate.Text = DateTime.Now.ToString("yyyy-MM-dd");
            }
        }

        protected void btnSubmit_Click(object sender, EventArgs e)
        {
            lblMsg.CssClass = "d-block mb-3 text-danger";

            if (string.IsNullOrWhiteSpace(ddlFoodType.SelectedValue) ||
                string.IsNullOrWhiteSpace(txtQuantity.Text) ||
                string.IsNullOrWhiteSpace(txtAddress.Text))
            {
                lblMsg.Text = "Please fill all required fields.";
                return;
            }

            var urgency = rbHigh.Checked ? "High"
                        : rbMedium.Checked ? "Medium"
                        : "Low";

            var userId = Convert.ToInt32(Session["UserId"]);
            var foodType = ddlFoodType.SelectedValue;

            DbHelper.ExecuteNonQuery(@"
                SET XACT_ABORT ON;
                BEGIN TRY
                  BEGIN TRANSACTION;
                INSERT INTO Requests
                  (RequestedByUserId, FoodType, Category, Quantity,
                   RequiredDate, Address, Notes, Urgency, Status)
                VALUES
                  (@u, @t, @c, @q, @rd, @ad, @n, @ur, 'Pending');

                INSERT INTO Notifications (UserId, Title, Message, Icon, IsRead)
                VALUES (@u, @title, @message, @icon, 0);
                  COMMIT TRANSACTION;
                END TRY
                BEGIN CATCH
                  IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                  THROW;
                END CATCH",
                new SqlParameter("@u", userId),
                new SqlParameter("@t", foodType),
                new SqlParameter("@c", string.IsNullOrEmpty(ddlCategory.SelectedValue)
                                          ? (object)DBNull.Value
                                          : ddlCategory.SelectedValue),
                new SqlParameter("@q", txtQuantity.Text.Trim()),
                new SqlParameter("@rd", string.IsNullOrWhiteSpace(txtRequiredDate.Text)
                                          ? (object)DBNull.Value
                                          : DateTime.Parse(txtRequiredDate.Text)),
                new SqlParameter("@ad", txtAddress.Text.Trim()),
                new SqlParameter("@n", txtNotes.Text.Trim()),
                new SqlParameter("@ur", urgency),
                new SqlParameter("@title", "Food request submitted"),
                new SqlParameter("@message", "Your request for " + foodType + " was submitted and is pending."),
                new SqlParameter("@icon", "📦"));

            Response.Redirect("RequestSuccess.aspx");
        }
    }
}