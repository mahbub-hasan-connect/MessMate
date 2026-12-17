namespace MessMate.Domain.Common;

/// <summary>
/// The resident rules every new mess starts with (version 1). New members accept them as
/// terms and conditions when they sign up; the Manager can publish a changed version any time.
/// </summary>
public static class DefaultMessRules
{
    /// <summary>The default rules text, exactly as the mess owner wrote it.</summary>
    public const string Content = """
        Resident Rules and Agreement

        1. Commencement of Tenancy and Initial Payment
        Upon commencing tenancy, the resident shall pay the first month's rent, the required security deposit, and a non-refundable service charge for the first month only.

        2. Security Deposit Adjustment
        The security deposit shall be applied toward the rent of the resident’s final month. The resident shall pay the rent for the month in which they vacate the premises at the beginning of that month, in the same manner as for all other months.
        Any outstanding charges for utility bills, meals, or other dues shall be deducted from the security deposit.
        The remaining balance, if any, shall be refunded to the resident on the day they vacate the premises.

        3. Payment of Rent and Bills
        The resident shall pay the monthly rent and all applicable shared bills on or before the 7th day of each month.

        4. Meal Participation
        The resident must participate in the regular meal system.

        5. Cleaning Responsibilities
        Each resident shall perform cleaning duties on the day allocated to them.
        If a resident fails to perform their cleaning duties on the assigned day, they shall be required to perform cleaning duties for consecutive days as determined by the authorities.

        6. Guest and Partner Policy
        Partners or overnight guests are not allowed.

        7. Substance Use Policy
        Residents shall not consume, possess, or distribute any form of tobacco, smoking products, alcoholic beverages, or any illegal or intoxicating substances within the premises.
        Violation of this rule may result in immediate termination of residency.

        8. Illegal Activities
        Residents shall not engage in any illegal activities within the premises under any circumstances.

        10. Damage and Property Liability
        Each resident shall be responsible for maintaining the premises and shared property in good condition.
        Any damage caused by a resident must be repaired or compensated for by that resident.

        11. Notice Period for Leaving
        A resident must provide a minimum of sixty (60) days’ prior notice before vacating the premises.

        12. Termination of Residency
        The authorities reserve the right to terminate the residency of any resident who is uncooperative, disruptive, or in violation of these rules.
        In such cases
        No refund shall be provided, and
        The resident shall be liable to pay a penalty equivalent to two months’ rent.

        13. Rights
        Authorities’ decision on any matter will be final.
        """;
}
