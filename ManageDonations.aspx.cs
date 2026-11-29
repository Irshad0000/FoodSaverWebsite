using System;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace FoodSaver
{
    public partial class ManageDonations : Page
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

        protected void rptDonations_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName != "UpdateStatus")
                return;

            var statusDropDown = (DropDownList)e.Item.FindControl("ddlRowStatus");
            var status = statusDropDown.SelectedValue;

            if (!IsValidStatus(status))
                return;

            DbHelper.ExecuteNonQuery(
                "UPDATE Donations SET Status=@s WHERE Id=@d",
                new SqlParameter("@s", status),
                new SqlParameter("@d", Convert.ToInt32(e.CommandArgument)));

            Bind();
        }

        private static bool IsValidStatus(string status)
        {
            return status == "Pending" || status == "Completed" || status == "Cancelled";
        }

        private void Bind()
        {
            var search = txtSearch.Text.Trim();
            var status = ddlStatus.SelectedValue;

            var sql = @"
                SELECT d.*, 
                       donorProfile.FullName AS DonorName,
                       ngoProfile.FullName AS NGOName
                FROM Donations d
                LEFT JOIN Profiles donorProfile ON donorProfile.UserId = d.DonorId
                LEFT JOIN Profiles ngoProfile ON ngoProfile.UserId = d.ClaimedByNGOId
                WHERE (@s = '' OR d.FoodName LIKE '%' + @s + '%')
                  AND (@st = '' OR d.Status = @st)
                ORDER BY d.CreatedAt DESC";

            var dt = DbHelper.ExecuteQuery(sql,
                new SqlParameter("@s", search),
                new SqlParameter("@st", status));

            if (dt.Rows.Count > 0)
            {
                rptDonations.DataSource = dt;
                rptDonations.DataBind();
                lblShowing.Text = "Showing " + dt.Rows.Count + " entries";
                lblNone.Visible = false;
            }
            else
            {
                lblNone.Visible = true;
                lblShowing.Text = "";
            }
        }
    }
}