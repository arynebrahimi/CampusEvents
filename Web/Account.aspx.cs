using System;
using CampusEvents.Application;
using CampusEvents.Infrastructure;

namespace CampusEvents.Web
{
    public partial class Account : SitePage
    {
        private bool SigningUp => Request.QueryString["mode"] == "register";

        protected void Page_Load(object sender, EventArgs e)
        {
            NameBox.Visible = Hint.Visible = SigningUp;
            Heading.Text = SubmitAccount.Text = SigningUp ? "ثبت‌نام دانشجو" : "ورود";
            SwitchMode.NavigateUrl = SigningUp ? "Account.aspx" : "Account.aspx?mode=register";
            SwitchMode.Text = SigningUp ? "حساب دارم، ورود" : "ساخت حساب دانشجویی";
            Secret.Attributes["autocomplete"] = SigningUp ? "new-password" : "current-password";
        }

        protected void SubmitAccount_Click(object sender, EventArgs e)
        {
            using (var db = new CampusDb())
            {
                var accounts = new Accounts(db, new Passwords());
                var user = SigningUp
                    ? accounts.Register(FullName.Text, Email.Text, Secret.Text)
                    : accounts.Login(Email.Text, Secret.Text);
                if (user == null)
                {
                    ErrorMessage.Text = SigningUp
                        ? "نام، ایمیل و طول رمز را بررسی کنید. اگر قبلاً ثبت‌نام کرده‌اید، وارد شوید."
                        : "ایمیل یا رمز عبور درست نیست.";
                    return;
                }
                ChangeLogin(user.Id);
            }
        }
    }
}
