namespace VCIIAMS.Web.Models
{
    public class TrialBalanceViewModel
    {
        public DateTime AsOf { get; set; }
        public IReadOnlyList<TrialBalanceLine> Lines { get; set; } = Array.Empty<TrialBalanceLine>();
        public decimal TotalDebits => Lines.Sum(line => line.Debit);
        public decimal TotalCredits => Lines.Sum(line => line.Credit);
    }

    public class TrialBalanceLine
    {
        public int AccountId { get; set; }
        public string AccountCode { get; set; } = string.Empty;
        public string AccountName { get; set; } = string.Empty;
        public decimal NetBalance { get; set; }
        public decimal Debit => Math.Max(NetBalance, 0);
        public decimal Credit => Math.Max(-NetBalance, 0);
    }
}
