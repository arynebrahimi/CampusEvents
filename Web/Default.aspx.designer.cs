using System.Web.UI.WebControls;
namespace CampusEvents.Web
{
    public partial class Home
    {
        protected PlaceHolder Guest, SignedIn;
        protected Literal AccountLabel;
        protected Button SearchButton, LogoutButton;
        protected TextBox Search;
        protected DropDownList Category;
        protected Literal Summary;
        protected Repeater Cards;
    }
}
