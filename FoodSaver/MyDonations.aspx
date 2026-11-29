<%@ Page Language="C#" MasterPageFile="~/Dashboard.Master" AutoEventWireup="true" CodeBehind="MyDonations.aspx.cs" Inherits="FoodSaver.MyDonations" %>
<asp:Content ID="C1" ContentPlaceHolderID="MainContent" runat="server">

<div class="db-crumbs">
  <a href="Dashboard.aspx">Dashboard</a> &rsaquo; My Donations
</div>

<div class="db-header">
  <h2>My Donations</h2>
</div>

<div class="panel">
  <asp:Repeater ID="rptMy" runat="server">
    <ItemTemplate>
      <div class="list-row">
        <div class="thumb">
          <asp:Image ID="imgDonation" runat="server"
                     ImageUrl='<%# ResolveUrl("~/" + Convert.ToString(Eval("ImagePath"))) %>'
                     AlternateText="Food donation"
                     Visible='<%# !string.IsNullOrEmpty(Convert.ToString(Eval("ImagePath"))) %>' />
          <asp:Literal ID="litFoodPlaceholder" runat="server"
                       Text='<%# string.IsNullOrEmpty(Convert.ToString(Eval("ImagePath"))) ? "🍲" : "" %>' />
        </div>
        <div class="info">
          <div class="name"><%# Eval("FoodName") %></div>
          <div class="sub">
            <%# Eval("Quantity") %> • <%# Eval("CreatedAt", "{0:dd MMM yyyy}") %><br />
            To: <%# Eval("NGOName") == DBNull.Value || Eval("NGOName") == null ? "—" : Eval("NGOName") %>
          </div>
        </div>
        <div class="right">
          <span class='<%# "badge-pill-fs badge-" + Eval("Status").ToString().ToLower() %>'>
            <%# Eval("Status") %>
          </span>
        </div>
      </div>
    </ItemTemplate>
  </asp:Repeater>

  <asp:Label ID="lblNone" runat="server" CssClass="text-muted d-block text-center py-4"
             Text="You haven't made any donations yet." Visible="false" />

  <div class="pager">
    <span>Showing all entries</span>
  </div>
</div>

</asp:Content>