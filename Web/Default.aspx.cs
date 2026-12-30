using CampusEvents.Application;
using CampusEvents.Domain;
using CampusEvents.Infrastructure;
using System;
using System.Configuration;
using System.Globalization;
using System.Web;
using System.Web.Security;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace CampusEvents.Web
{
    public partial class Home : Page
    {
        protected PlaceHolder Guest, Member, MineNav, AdminNav, CreateNav, Catalog, AuthBox,
            NameBox, Editor, DetailsBox, OwnerPanel, EditLink, CancelBox, JoinBox, LeaveBox,
            AdminBox, Notice, NoResults, PublicHeader, LoginHint;
        protected Repeater Cards, Accounts, ConfirmedRows, WaitingRows;
        protected Person Me;
        protected Card Detail;
        protected Event Draft = new Event { Capacity = 20 };
        protected string Message, Heading, Term, Mode;
        protected bool Signup;
        protected EventCategory? Filter;
        private string key;
        private Campus app;
        private static readonly string[] Categories = { "کارگاه", "سمینار", "مسابقه", "بازدید علمی", "سایر" };
        private static readonly TimeZoneInfo Tehran = TimeZoneInfo.FindSystemTimeZoneById("Iran Standard Time");
        private static readonly Lazy<SqlStore> Storage = new Lazy<SqlStore>(() => {
            var connection = Environment.GetEnvironmentVariable("CAMPUS_DB");
            var local = string.IsNullOrWhiteSpace(connection);
            var store = new SqlStore(local ? ConfigurationManager.ConnectionStrings["CampusDb"].ConnectionString : connection);
            if (local || Environment.GetEnvironmentVariable("CAMPUS_DEMO") == "1") store.SeedDemo();
            return store;
        });

        protected string Label(EventCategory c) => Categories[(int)c];
        protected string RoleName(UserRole r) => r == UserRole.Admin ? "مدیر" : r == UserRole.Student ? "دانشجو" : "برگزارکننده";
        protected string Local(DateTime utc, bool edit = false)
        {
            if (utc == default(DateTime)) return "";
            return TimeZoneInfo.ConvertTimeFromUtc(utc, Tehran)
                .ToString(edit ? "yyyy-MM-dd'T'HH:mm" : "yyyy/MM/dd  HH:mm", CultureInfo.InvariantCulture);
        }

        private DateTime DateField(string field)
        {
            DateTime d;
            if (!DateTime.TryParseExact(Request.Form[field], "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out d) || Tehran.IsInvalidTime(d)) throw new RuleException("زمان معتبر وارد کنید.");
            return TimeZoneInfo.ConvertTimeToUtc(d, Tehran);
        }

        private static int Number(string value)
        {
            int n;
            if (!int.TryParse(value, out n) || n < 0) throw new RuleException("عدد وارد شده معتبر نیست.");
            return n;
        }

        protected override void OnInit(EventArgs e)
        {
            Response.Cache.SetNoStore();
            var token = Session["csrf"] as string;
            if (token == null) Session["csrf"] = token = Guid.NewGuid().ToString("N");
            ViewStateUserKey = token;
            if (Request.HttpMethod == "POST" && Request.Form["csrf"] != token)
                throw new HttpException(403, "Refresh the page.");
            ClientScript.RegisterHiddenField("csrf", token);
            base.OnInit(e);
        }

        private void RedirectTo(string page)
        {
            Response.Redirect("~/Default.aspx" + page, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            app = new Campus(Storage.Value, new Passwords(), () => DateTime.UtcNow);
            key = Request.IsAuthenticated ? Context.User.Identity.Name : null;
            Me = app.Current(key);
            if (Me == null) key = null;
            Guest.Visible = Me == null;
            Member.Visible = Me != null;
            AdminNav.Visible = Me != null && Me.Role == UserRole.Admin;
            MineNav.Visible = Me != null && Me.Role != UserRole.Admin;
            CreateNav.Visible = Me != null && Me.Role == UserRole.Organizer;
            Catalog.Visible = Editor.Visible = DetailsBox.Visible = AdminBox.Visible = AuthBox.Visible = false;
            Mode = Request.QueryString["v"] ?? "";
            Message = Session["message"] as string;
            Session.Remove("message");
            try
            {
                if (Request.HttpMethod == "POST")
                {
                    try { Submit(); return; }
                    catch (RuleException ex) { Message = ex.Message; }
                }
                Show();
            }
            catch (RuleException ex) { Message = ex.Message; }
            Notice.Visible = !string.IsNullOrEmpty(Message);
        }

        private void Submit()
        {
            string cmd = Request.Form["cmd"];
            string next = "";
            if (cmd == "signup" || cmd == "login" || cmd == "logout")
            {
                if (cmd == "logout")
                {
                    if (Me != null) app.Logout(key);
                    FormsAuthentication.SignOut();
                }
                else
                {
                    if (Me != null) throw new RuleException("ابتدا خارج شوید.");
                    var email = Request.Form["email"];
                    var password = Request.Unvalidated.Form["password"];
                    var ticket = cmd == "signup" ? app.SignUp(Request.Form["name"], email, password)
                        : app.Login(email, password);
                    FormsAuthentication.SetAuthCookie(ticket, false);
                }
                Session.Clear();
                Session.Abandon();
            }
            else if (cmd == "search")
            {
                next = "?q=" + HttpUtility.UrlEncode(Request.Form["q"]) + "&cat=" + HttpUtility.UrlEncode(Request.Form["cat"]);
            }
            else
            {
                var parts = (cmd ?? "").Split(':');
                if (parts.Length != 2) throw new RuleException("درخواست معتبر نیست.");
                int id = Number(parts[1]);
                next = "?v=event&id=" + id;
                switch (parts[0])
                {
                    case "join": app.Register(key, id); break;
                    case "leave": app.Withdraw(key, id); break;
                    case "cancel": app.CancelEvent(key, id); next = "?v=mine"; break;
                    case "toggle": case "promote":
                        app.ManageUser(key, id, parts[0] == "promote");
                        next = "?v=admin"; break;
                    case "save":
                        app.Save(key, id, new EventInput { Title = Request.Form["title"], Description = Request.Form["description"],
                            Location = Request.Form["location"], Category = (EventCategory)Number(Request.Form["category"]),
                            Capacity = Number(Request.Form["capacity"]), Start = DateField("start"), End = DateField("end") });
                        next = "?v=mine"; break;
                    default: throw new RuleException("عملیات نامعتبر است.");
                }
                Session["message"] = "تغییرات ثبت شد.";
            }
            RedirectTo(next);
        }

        private void Show()
        {
            Signup = Mode == "signup";
            var id = Number(Request.QueryString["id"] ?? "0");
            switch (Mode)
            {
                case "login": case "signup":
                    if (Me != null) { RedirectTo(""); return; }
                    NameBox.Visible = Signup;
                    AuthBox.Visible = true;
                    break;
                case "admin":
                    Accounts.DataSource = app.Users(key);
                    Accounts.DataBind();
                    AdminBox.Visible = true;
                    break;
                case "edit":
                    if (Me == null || Me.Role != UserRole.Organizer) throw new RuleException("فقط برگزارکننده دسترسی دارد.");
                    if (id > 0)
                    {
                        var card = app.Details(key, id, true);
                        if (!card.Edit) throw new RuleException("ویرایش این رویداد ممکن نیست.");
                        Draft = card.Item;
                    }
                    Editor.Visible = true;
                    break;
                case "event":
                    Detail = app.Details(key, id);
                    OwnerPanel.Visible = Detail.Manage;
                    EditLink.Visible = Detail.Edit;
                    CancelBox.Visible = !Detail.Item.IsCancelled;
                    JoinBox.Visible = Detail.Join;
                    LeaveBox.Visible = Detail.Leave;
                    LoginHint.Visible = Me == null;
                    ConfirmedRows.DataSource = Detail.Participants;
                    WaitingRows.DataSource = Detail.Queue;
                    ConfirmedRows.DataBind();
                    WaitingRows.DataBind();
                    DetailsBox.Visible = true;
                    break;
                default:
                    bool mine = Mode == "mine";
                    Heading = mine ? "رویدادهای من" : "رویدادهای پیش رو";
                    PublicHeader.Visible = !mine;
                    Term = mine ? "" : Request.QueryString["q"];
                    if (!mine && !string.IsNullOrEmpty(Request.QueryString["cat"]))
                        Filter = (EventCategory)Number(Request.QueryString["cat"]);
                    var items = app.List(key, mine, Term, Filter);
                    NoResults.Visible = items.Count == 0;
                    Cards.DataSource = items;
                    Cards.DataBind();
                    Catalog.Visible = true;
                    break;
            }
        }

        protected string Input(string field, string fallback)
        {
            return Request.HttpMethod == "POST" ? Request.Form[field] ?? fallback : fallback;
        }
    }
}
