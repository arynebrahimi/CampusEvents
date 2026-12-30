using System;
using System.Web;
using System.Web.UI;
using System.Web.Security;

namespace CampusEvents.Web
{
    public abstract class SitePage : Page
    {
        protected override void OnInit(EventArgs e)
        {
            Response.Cache.SetNoStore();
            var token = Session["FormKey"] as string;
            if (token == null)
            {
                token = Guid.NewGuid().ToString("N");
                Session["FormKey"] = token;
            }
            ViewStateUserKey = token;
            if (Request.HttpMethod == "POST" && Request.Form["FormKey"] != token)
                throw new HttpException(403, "Reload the page and try again.");
            ClientScript.RegisterHiddenField("FormKey", token);
            base.OnInit(e);
        }

        protected void ChangeLogin(int? id)
        {
            Session.Clear();
            Session.Abandon();
            if (id.HasValue) FormsAuthentication.SetAuthCookie(id.Value.ToString(), false);
            else FormsAuthentication.SignOut();
            Response.Redirect("~/Default.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
