<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Account.aspx.cs" Inherits="CampusEvents.Web.Account" %>
<!doctype html>
<html lang="fa" dir="rtl"><head>
<meta charset="utf-8"/><meta name="viewport" content="width=device-width,initial-scale=1"/>
<title>حساب کاربری | رویدادهای دانشگاه</title>
<style>
*{box-sizing:border-box}body{background:#f4f6fb;color:#142747;font:16px/1.9 Tahoma,sans-serif}
main{width:min(96%,460px);margin:6vh auto}form{background:white;border:1px solid #dfe5ef;border-radius:20px;padding:1.6rem;margin:1rem 0}
a{color:#145793}h1{font-size:24px;margin-top:0}input{display:block;width:100%;border:1px solid #bac6d8;border-radius:9px;padding:.55rem;font:inherit;margin:.25rem 0 1rem}
input[type=submit]{background:#142747;color:white;cursor:pointer}small{color:#50617b}div[role=alert]{color:#a51639}
</style></head>
<body><main><a href="Default.aspx">بازگشت به رویدادها</a>
<form runat="server">
<h1><asp:Literal ID="Heading" runat="server"/></h1>
<div role="alert"><asp:Literal ID="ErrorMessage" runat="server" Mode="Encode"/></div>
<asp:Panel ID="NameBox" runat="server">
<label for="FullName">نام و نام خانوادگی</label>
<asp:TextBox ID="FullName" runat="server" MaxLength="100" autocomplete="name" required="required"/>
</asp:Panel>
<label for="Email">ایمیل</label>
<asp:TextBox ID="Email" runat="server" TextMode="Email" dir="ltr" MaxLength="254" autocomplete="email" required="required"/>
<label for="Secret">رمز عبور</label>
<asp:TextBox ID="Secret" runat="server" TextMode="Password" dir="ltr" MaxLength="128" required="required"/>
<asp:Panel ID="Hint" runat="server"><small>رمز عبور باید بین ۱۲ تا ۱۲۸ کاراکتر باشد.</small></asp:Panel>
<asp:Button ID="SubmitAccount" runat="server" OnClick="SubmitAccount_Click"/>
<asp:HyperLink ID="SwitchMode" runat="server"/>
</form></main></body></html>
