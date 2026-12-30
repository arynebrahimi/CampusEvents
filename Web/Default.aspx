<%@ Page Language="C#" CodeBehind="Default.aspx.cs" Inherits="CampusEvents.Web.Home" AutoEventWireup="true" EnableViewState="false" %>
<%@ Import Namespace="CampusEvents.Domain" %>
<%@ Import Namespace="CampusEvents.Application" %>
<!doctype html>
<html lang="fa" dir="rtl">
<head>
<meta charset="utf-8"/><meta name="viewport" content="width=device-width,initial-scale=1"/>
<title>رویدادهای دانشگاه | Campus Events</title>
<link rel="stylesheet" href="site.css?v=2"/>
</head>
<body><form id="site" runat="server">
<nav><a class="brand" href="Default.aspx"><span>◈</span> رویدادهای دانشگاه</a>
<asp:PlaceHolder ID="MineNav" runat="server"><a href="?v=mine">رویدادهای من</a></asp:PlaceHolder>
<asp:PlaceHolder ID="CreateNav" runat="server"><a href="?v=edit">＋ رویداد جدید</a></asp:PlaceHolder>
<asp:PlaceHolder ID="AdminNav" runat="server"><a href="?v=admin">مدیریت کاربران</a></asp:PlaceHolder>
<asp:PlaceHolder ID="Guest" runat="server"><a href="?v=login">ورود</a><a class="btn" href="?v=signup">ثبت‌نام دانشجو</a></asp:PlaceHolder>
<asp:PlaceHolder ID="Member" runat="server"><span><%: Me.Name %> · <%: RoleName(Me.Role) %></span>
<button class="sub" name="cmd" value="logout" type="submit" formnovalidate>خروج</button></asp:PlaceHolder>
</nav>
<main>
<asp:PlaceHolder ID="Notice" runat="server"><p class="notice" role="alert"><%: Message %></p></asp:PlaceHolder>
<asp:PlaceHolder ID="Catalog" runat="server">
<header><small dir="ltr">CAMPUS EVENTS</small><h1><%: Heading %></h1>
<asp:PlaceHolder ID="PublicHeader" runat="server">
<div class="line"><input type="search" aria-label="عنوان" name="q" value="<%: Term %>" maxlength="180" placeholder="جست‌وجو در عنوان رویداد"/>
<select name="cat" aria-label="دسته‌بندی"><option value="">همه دسته‌ها</option>
<% for(int i=0;i<5;i++){ %><option value="<%= i %>" <%= Filter == (EventCategory)i ? "selected" : "" %>><%: Label((EventCategory)i) %></option><% } %>
</select><button name="cmd" value="search">جست‌وجو</button><a href="Default.aspx">پاک کردن</a></div>
</asp:PlaceHolder></header>
<asp:PlaceHolder ID="NoResults" runat="server"><p class="box">رویدادی برای نمایش وجود ندارد.</p></asp:PlaceHolder>
<div class="grid">
<asp:Repeater runat="server" ID="Cards"><ItemTemplate>
<article class="box">
<div class="row"><b class="tag"><%# HttpUtility.HtmlEncode(Label(((Card)Container.DataItem).Item.Category)) %></b><span><%# HttpUtility.HtmlEncode(((Card)Container.DataItem).Status) %></span></div>
<h2><a href="?v=event&amp;id=<%# ((Card)Container.DataItem).Item.Id %>"><%# HttpUtility.HtmlEncode(((Card)Container.DataItem).Item.Title) %></a></h2>
<time dir="ltr"><%# HttpUtility.HtmlEncode(Local(((Card)Container.DataItem).Item.StartsUtc)) %></time>
<p><%# HttpUtility.HtmlEncode(((Card)Container.DataItem).Item.Location) %></p>
<asp:PlaceHolder runat="server" Visible="<%# ((Card)Container.DataItem).Manage %>"><p>قطعی <%# HttpUtility.HtmlEncode(((Card)Container.DataItem).Confirmed) %> · صف انتظار <%# HttpUtility.HtmlEncode(((Card)Container.DataItem).Waiting) %></p></asp:PlaceHolder>
<div class="row bottom"><b><%# HttpUtility.HtmlEncode(((Card)Container.DataItem).Free) %> جای خالی از <%# HttpUtility.HtmlEncode(((Card)Container.DataItem).Item.Capacity) %></b>
<a class="more" href="?v=event&amp;id=<%# ((Card)Container.DataItem).Item.Id %>">جزئیات ←</a></div></article>
</ItemTemplate></asp:Repeater>
</div></asp:PlaceHolder>

<asp:PlaceHolder ID="AuthBox" runat="server">
<section class="box narrow"><h1><%: Signup ? "ثبت‌نام دانشجو" : "ورود" %></h1>
<asp:PlaceHolder runat="server" ID="NameBox"><label>نام و نام خانوادگی<input name="name" autocomplete="name" maxlength="100" required value="<%: Input("name","") %>"/></label></asp:PlaceHolder>
<label>ایمیل<input type="email" name="email" autocomplete="email" dir="ltr" maxlength="254" required value="<%: Input("email","") %>"/></label>
<label>رمز عبور<input type="password" dir="ltr" name="password" autocomplete="<%= Signup ? "new-password" : "current-password" %>" maxlength="128" required/></label>
<p><%: Signup ? "رمز باید بین ۱۲ تا ۱۲۸ کاراکتر باشد." : "" %></p>
<div class="row"><button name="cmd" value="<%= Signup ? "signup" : "login" %>"><%: Signup ? "ساخت حساب" : "ورود" %></button>
<a href="<%= Signup ? "?v=login" : "?v=signup" %>"><%: Signup ? "حساب دارم" : "ساخت حساب دانشجویی" %></a></div>
</section></asp:PlaceHolder>

<asp:PlaceHolder ID="Editor" runat="server">
<section class="box editor"><h1><%: Draft.Id == 0 ? "ایجاد رویداد" : "ویرایش رویداد" %></h1>
<label>عنوان<input name="title" maxlength="180" required value="<%: Input("title", Draft.Title) %>"/></label>
<label>توضیحات<textarea name="description" rows="4" maxlength="4000" required><%: Input("description", Draft.Description) %></textarea></label>
<div class="line"><label>دسته‌بندی<select name="category">
<% for(int i=0;i<5;i++){ %><option value="<%= i %>" <%= Input("category", ((int)Draft.Category).ToString()) == i.ToString() ? "selected" : "" %>><%: Label((EventCategory)i) %></option><% } %>
</select></label>
<label>ظرفیت<input type="number" name="capacity" min="1" required value="<%: Input("capacity", Draft.Capacity.ToString()) %>"/></label></div>
<label>مکان برگزاری<input name="location" maxlength="200" required value="<%: Input("location", Draft.Location) %>"/></label>
<div class="line"><label>شروع به وقت تهران<input type="datetime-local" dir="ltr" required name="start" value="<%: Input("start",Local(Draft.StartsUtc,true)) %>"/></label>
<label>پایان به وقت تهران<input type="datetime-local" dir="ltr" required name="end" value="<%: Input("end",Local(Draft.EndsUtc,true)) %>"/></label></div>
<button name="cmd" value="save:<%= Draft.Id %>">ذخیره رویداد</button>
</section></asp:PlaceHolder>

<asp:PlaceHolder ID="DetailsBox" runat="server">
<section class="box"><div class="row"><span class="tag"><%: Label(Detail.Item.Category) %></span><b><%: Detail.Status %></b></div>
<h1><%: Detail.Item.Title %></h1><p class="description"><%: Detail.Item.Description %></p>
<div class="facts"><div>برگزارکننده<b><%: Detail.Owner %></b></div><div>مکان<b><%: Detail.Item.Location %></b></div>
<div>شروع<b dir="ltr"><%: Local(Detail.Item.StartsUtc) %></b></div><div>پایان<b dir="ltr"><%: Local(Detail.Item.EndsUtc) %></b></div>
<div>ظرفیت باقی‌مانده<b><%: Detail.Free %> از <%: Detail.Item.Capacity %></b></div></div>
<asp:PlaceHolder runat="server" ID="LoginHint"><a href="?v=login">برای ثبت‌نام وارد شوید</a></asp:PlaceHolder>
<asp:PlaceHolder runat="server" ID="JoinBox"><button name="cmd" value="join:<%= Detail.Item.Id %>"><%: Detail.Free > 0 ? "ثبت‌نام در رویداد" : "پیوستن به صف انتظار" %></button></asp:PlaceHolder>
<asp:PlaceHolder runat="server" ID="LeaveBox"><button class="danger" name="cmd" value="leave:<%= Detail.Item.Id %>" onclick="return confirm('ثبت‌نام شما لغو شود؟')">لغو ثبت‌نام</button></asp:PlaceHolder>
<asp:PlaceHolder runat="server" ID="OwnerPanel">
<div class="row"><asp:PlaceHolder runat="server" ID="EditLink"><a class="btn" href="?v=edit&amp;id=<%= Detail.Item.Id %>">ویرایش رویداد</a></asp:PlaceHolder>
<asp:PlaceHolder runat="server" ID="CancelBox"><button class="danger" name="cmd" value="cancel:<%= Detail.Item.Id %>" onclick="return confirm('رویداد برای همه لغو شود؟')">لغو رویداد</button></asp:PlaceHolder></div>
<h2>شرکت‌کنندگان قطعی · <%: Detail.Confirmed %></h2>
<asp:Repeater runat="server" ID="ConfirmedRows"><ItemTemplate>
<div class="person"><strong><%# HttpUtility.HtmlEncode(((Person)Container.DataItem).Position) %>. <%# HttpUtility.HtmlEncode(((Person)Container.DataItem).Name) %></strong><span dir="ltr"><%# HttpUtility.HtmlEncode(((Person)Container.DataItem).Email) %></span></div>
</ItemTemplate></asp:Repeater>
<h2>صف انتظار · <%: Detail.Waiting %></h2>
<asp:Repeater runat="server" ID="WaitingRows"><ItemTemplate>
<div class="person"><strong><%# HttpUtility.HtmlEncode(((Person)Container.DataItem).Position) %>. <%# HttpUtility.HtmlEncode(((Person)Container.DataItem).Name) %></strong><span dir="ltr"><%# HttpUtility.HtmlEncode(((Person)Container.DataItem).Email) %></span></div>
</ItemTemplate></asp:Repeater>
</asp:PlaceHolder></section></asp:PlaceHolder>

<asp:PlaceHolder ID="AdminBox" runat="server">
<section class="box"><h1>مدیریت کاربران</h1><p>برای اعطای نقش برگزارکننده، یک حساب دانشجویی فعال بدون سابقه ثبت‌نام انتخاب کنید.</p>
<asp:Repeater runat="server" ID="Accounts"><ItemTemplate>
<div class="person"><div><strong><%# HttpUtility.HtmlEncode(((Person)Container.DataItem).Name) %></strong> · <%# HttpUtility.HtmlEncode(RoleName(((Person)Container.DataItem).Role)) %> · <%# HttpUtility.HtmlEncode(((Person)Container.DataItem).Disabled ? "غیرفعال" : "فعال") %><br/><bdi><%# HttpUtility.HtmlEncode(((Person)Container.DataItem).Email) %></bdi></div>
<asp:PlaceHolder runat="server" Visible="<%# ((Person)Container.DataItem).CanPromote %>"><button name="cmd" value="promote:<%# ((Person)Container.DataItem).Id %>" onclick="return confirm('نقش این کاربر تغییر کند؟')">اعطای نقش برگزارکننده</button></asp:PlaceHolder>
<asp:PlaceHolder runat="server" Visible="<%# ((Person)Container.DataItem).CanToggle %>"><button class="sub" name="cmd" value="toggle:<%# ((Person)Container.DataItem).Id %>"><%# HttpUtility.HtmlEncode(((Person)Container.DataItem).Disabled ? "فعال‌سازی" : "غیرفعال‌سازی") %></button></asp:PlaceHolder></div>
</ItemTemplate></asp:Repeater></section></asp:PlaceHolder>
<footer>همه زمان‌ها به وقت تهران و تاریخ‌ها میلادی هستند.</footer>
</main></form>
<script>
document.querySelectorAll('input').forEach(function(field){
 field.addEventListener('keydown', function(e){
  if(e.key==='Enter'){e.preventDefault();var b=document.querySelector('main button[name=cmd]');if(b)b.click();}
 });
});
</script>
</body></html>
