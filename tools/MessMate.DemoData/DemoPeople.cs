using MessMate.Application.Features.Profiles;

namespace MessMate.DemoData;

/// <summary>One made-up person: how they log in, and what their account is for.</summary>
/// <param name="Login">The part of the email before the @.</param>
/// <param name="FullName">Made-up name.</param>
/// <param name="Shows">What you see when you log in as this person.</param>
internal sealed record DemoPerson(string Login, string FullName, string Shows)
{
    public string Email => $"{Login}@{DemoPeople.EmailDomain}";
}

/// <summary>Every demo account. ".test" is a reserved ending, so none of these can be a real address.</summary>
internal static class DemoPeople
{
    public const string EmailDomain = "demo.test";
    public const string Password = "Demo@1234";

    public static readonly DemoPerson Manager = new("manager", "Tanvir Ahmed", "Manager of Shapla House: approvals waiting, rent due, low balances, two closed months");
    public static readonly DemoPerson CoHost = new("cohost", "Sakib Rahman", "Co-host: enters meals and bazar for all, approves bazar but not their own");
    public static readonly DemoPerson CoHost2 = new("cohost2", "Nayeem Islam", "Second co-host: can approve the first co-host's bazar; paid more rent than due");
    public static readonly DemoPerson Member = new("member", "Arif Hossain", "Member: rent partly paid, profile change waiting, all four documents, days away planned");
    public static readonly DemoPerson LowBalance = new("lowbalance", "Imran Kabir", "Member who owes money: negative meal balance, unpaid rent this month and last, rejected bazar");
    public static readonly DemoPerson RulesPending = new("rules", "Fahim Chowdhury", "Member who must accept the changed mess rules first; balance is low but not negative");
    public static readonly DemoPerson NewMember = new("newmember", "Rakib Uddin", "Joined this month by a request the manager approved; no deposit yet");
    public static readonly DemoPerson TwoMesses = new("twomesses", "Mahin Sarker", "In two messes, so the mess list opens first; eats no meals in Shapla House");
    public static readonly DemoPerson Left = new("left", "Shuvo Das", "Left Shapla House last month; the old records stay");
    public static readonly DemoPerson Waiting = new("waiting", "Jahid Hasan", "Asked to join Shapla House and is waiting for the manager");
    public static readonly DemoPerson Waiting2 = new("waiting2", "Sabbir Alam", "A second waiting request, without a message");
    public static readonly DemoPerson Declined = new("declined", "Kamrul Bari", "Join request was declined");
    public static readonly DemoPerson NoMess = new("nomess", "Rifat Karim", "Has an account but no mess yet");
    public static readonly DemoPerson NoProfile = new("noprofile", "(none)", "Has an account but must fill in the profile first");
    public static readonly DemoPerson Manager2 = new("manager2", "Asif Mahmud", "Manager of Padma Boys Mess: automatic meals, requests off, two finished months still open");
    public static readonly DemoPerson Member2 = new("member2", "Sajid Anwar", "Member of Padma Boys Mess: automatic meals, some days changed");
    public static readonly DemoPerson NewManager = new("newmanager", "Zahid Iqbal", "Manager of a brand-new, empty mess");

    public static readonly IReadOnlyList<DemoPerson> All =
    [
        Manager, CoHost, CoHost2, Member, LowBalance, RulesPending, NewMember, TwoMesses, Left,
        Waiting, Waiting2, Declined, NoMess, NoProfile, Manager2, Member2, NewManager,
    ];

    /// <summary>A valid, made-up profile. The numbers follow a plain pattern so nobody mistakes them for real ones.</summary>
    public static SubmitProfileRequest ProfileOf(DemoPerson person)
    {
        var number = All.ToList().IndexOf(person) + 1;
        string[] districts = ["Cumilla", "Bogura", "Khulna", "Sylhet", "Rangpur", "Barishal"];
        return new SubmitProfileRequest(
            person.FullName,
            $"017000000{number:00}",
            $"Demo house {number}, {districts[number % districts.Length]}",
            $"Guardian of {person.FullName}",
            $"018000000{number:00}",
            $"Relative of {person.FullName}",
            // Some people give one number for both, which is allowed.
            number % 3 == 0 ? $"018000000{number:00}" : $"019000000{number:00}",
            number % 2 == 0 ? "Demo University" : "Demo Software Ltd.");
    }
}
