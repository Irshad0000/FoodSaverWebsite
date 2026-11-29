using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;

namespace FoodSaver
{
    // Code-behind for Profile page - loads user details and saves profile edits
    public partial class Profile : Page
    {
        // Used by the markup to style the role badge (donor / ngo / admin)
        public string RoleClass { get; set; } = "";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["UserId"] == null)  // Only logged-in users can view their profile
            {
                Response.Redirect("Login.aspx");
                return;
            }

            // Load the profile only on first page load, not on postbacks
            if (!IsPostBack)
            {
                LoadProfile();
                SetEditMode(false);
            }
        }

        private void LoadProfile()
        {
            var userId = Convert.ToInt32(Session["UserId"]);
            var dt = DbHelper.ExecuteQuery(@"
                SELECT u.Email, u.Role, u.JoinedOn,
                       p.FullName, p.Phone, p.Address, p.ProfileImage
                FROM Users u
                INNER JOIN Profiles p ON p.UserId = u.Id
                WHERE u.Id=@u",
                new SqlParameter("@u", userId));

            // If the user record is missing, send them back to login
            if (dt.Rows.Count == 0) { Response.Redirect("Login.aspx"); return; }

            var r = dt.Rows[0];
            lblName.Text = Convert.ToString(r["FullName"]);
            lblEmail.Text = Convert.ToString(r["Email"]);
            lblPhone.Text = Convert.ToString(r["Phone"]);
            lblRole.Text = Convert.ToString(r["Role"]);
            lblJoined.Text = Convert.ToDateTime(r["JoinedOn"]).ToString("dd MMM yyyy");

            txtName.Text = Convert.ToString(r["FullName"]);
            txtEmail.Text = Convert.ToString(r["Email"]);
            txtPhone.Text = Convert.ToString(r["Phone"]);
            txtAddress.Text = Convert.ToString(r["Address"] == DBNull.Value ? "" : r["Address"]);

            // Avatar fallback - show the first letter of the user's name
            var initial = lblName.Text.Length > 0 ? lblName.Text.Substring(0, 1).ToUpper() : "?";
            initialSpan.InnerHtml = initial;

            var role = Convert.ToString(r["Role"]).ToLower();
            RoleClass = role; // donor / ngo / admin
        }

        // Saves the edited name, phone and address, then refreshes the profile
        protected void btnSave_Click(object sender, EventArgs e)
        {
            var name = txtName.Text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                SetEditMode(true);
                lblMsg.CssClass = "d-block mb-3 text-danger";
                lblMsg.Text = "Full name is required.";
                return;
            }

            var userId = Convert.ToInt32(Session["UserId"]);
            var updated = DbHelper.ExecuteNonQuery(
                "UPDATE Profiles SET FullName=@n, Phone=@p, Address=@a WHERE UserId=@u",
                new SqlParameter("@n", name),
                new SqlParameter("@p", txtPhone.Text.Trim()),
                new SqlParameter("@a", txtAddress.Text.Trim()),
                new SqlParameter("@u", userId));

            if (updated == 0)
            {
                SetEditMode(true);
                lblMsg.CssClass = "d-block mb-3 text-danger";
                lblMsg.Text = "Your profile could not be found. Please sign in again.";
                return;
            }

            Session["UserName"] = name;
            LoadProfile();
            SetEditMode(false);

            lblMsg.CssClass = "d-block mb-3 text-success";
            lblMsg.Text = "Profile updated successfully.";
        }

        // Allows the signed-in user to edit their profile fields
        protected void btnEditProfile_Click(object sender, EventArgs e)
        {
            SetEditMode(true);
            lblMsg.CssClass = "d-block mb-3 text-success";
            lblMsg.Text = "Update your details, then select Save Changes.";
        }

        private void SetEditMode(bool isEditing)
        {
            txtName.ReadOnly = !isEditing;
            txtPhone.ReadOnly = !isEditing;
            txtAddress.ReadOnly = !isEditing;
            btnEditProfile.Visible = !isEditing;
            btnSave.Visible = isEditing;
        }

    }
}