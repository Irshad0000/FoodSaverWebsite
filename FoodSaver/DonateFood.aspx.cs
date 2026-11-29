using System;
using System.Data.SqlClient;
using System.IO;
using System.Web.UI;

namespace FoodSaver
{
    public partial class DonateFood : Page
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
                txtPickupDate.Text = DateTime.Now.ToString("yyyy-MM-dd");
            }
        }

        protected void btnSubmit_Click(object sender, EventArgs e)
        {
            lblMsg.CssClass = "d-block mb-3 text-danger";

            if (string.IsNullOrWhiteSpace(txtFoodName.Text) ||
                string.IsNullOrWhiteSpace(ddlFoodType.SelectedValue) ||
                string.IsNullOrWhiteSpace(txtQuantity.Text) ||
                string.IsNullOrWhiteSpace(txtAddress.Text))
            {
                lblMsg.Text = "Please fill all required fields.";
                return;
            }

            // Handle image upload
            string imagePath = null;
            if (fileImage.HasFile)
            {
                try
                {
                    var ext = Path.GetExtension(fileImage.FileName).ToLowerInvariant();
                    if (ext != ".jpg" && ext != ".jpeg" && ext != ".png")
                    {
                        lblMsg.Text = "Only JPG and PNG images are allowed.";
                        return;
                    }

                    if (fileImage.PostedFile.ContentLength == 0)
                    {
                        lblMsg.Text = "Please choose a valid image.";
                        return;
                    }

                    if (fileImage.PostedFile.ContentLength > 5 * 1024 * 1024)
                    {
                        lblMsg.Text = "Image must be under 5 MB.";
                        return;
                    }

                    var folder = Server.MapPath("~/Uploads/");
                    if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

                    var fname = Guid.NewGuid().ToString("N") + ext;
                    fileImage.SaveAs(Path.Combine(folder, fname));
                    imagePath = "Uploads/" + fname;
                }
                catch (Exception ex)
                {
                    lblMsg.Text = "Image upload failed: " + ex.Message;
                    return;
                }
            }

            var userId = Convert.ToInt32(Session["UserId"]);
            var foodName = txtFoodName.Text.Trim();

            try
            {
                DbHelper.ExecuteNonQuery(@"
                    SET XACT_ABORT ON;
                    BEGIN TRY
                      BEGIN TRANSACTION;
                    INSERT INTO Donations
                      (DonorId, FoodName, FoodType, Category, Quantity,
                       PickupDate, PickupTime, Address, Notes, ImagePath, Status)
                    VALUES
                      (@d, @n, @t, @c, @q, @pd, @pt, @ad, @nt, @img, 'Pending');

                    INSERT INTO Notifications (UserId, Title, Message, Icon, IsRead)
                    VALUES (@d, @title, @message, @icon, 0);
                      COMMIT TRANSACTION;
                    END TRY
                    BEGIN CATCH
                      IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                      THROW;
                    END CATCH",
                    new SqlParameter("@d", userId),
                    new SqlParameter("@n", foodName),
                    new SqlParameter("@t", ddlFoodType.SelectedValue),
                    new SqlParameter("@c", ddlFoodCategorySafe()),
                    new SqlParameter("@q", txtQuantity.Text.Trim()),
                    new SqlParameter("@pd", string.IsNullOrWhiteSpace(txtPickupDate.Text)
                                              ? (object)DBNull.Value
                                              : DateTime.Parse(txtPickupDate.Text)),
                    new SqlParameter("@pt", txtPickupTime.Text.Trim()),
                    new SqlParameter("@ad", txtAddress.Text.Trim()),
                    new SqlParameter("@nt", txtNotes.Text.Trim()),
                    new SqlParameter("@img", (object)imagePath ?? DBNull.Value),
                    new SqlParameter("@title", "Donation submitted"),
                    new SqlParameter("@message", "Your donation of " + foodName + " was submitted and is pending."),
                    new SqlParameter("@icon", "🍲"));
            }
            catch
            {
                if (!string.IsNullOrEmpty(imagePath))
                {
                    var savedImage = Server.MapPath("~/" + imagePath);
                    if (File.Exists(savedImage)) File.Delete(savedImage);
                }

                lblMsg.Text = "Donation could not be saved. Please try again.";
                return;
            }

            Response.Redirect("DonateSuccess.aspx");
        }

        private string ddlFoodCategorySafe()
        {
            return string.IsNullOrEmpty(ddlCategory.SelectedValue)
                ? ""
                : ddlCategory.SelectedValue;
        }
    }
}