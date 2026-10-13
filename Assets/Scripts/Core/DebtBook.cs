using System;
using System.Collections.Generic;
using System.Text;
using RockBottom.Player;
using Unity.Collections;
using Unity.Netcode;

namespace RockBottom.Core
{
    /// <summary>One friendly loan: the debtor owes the creditor money (guest ids are the persistent per-install ids).</summary>
    [Serializable]
    public class DebtEntry { public string debtor, creditor, debtorName, creditorName; public int amount; }

    /// <summary>
    /// The guests' loan book (GDD 3.12/3.24): money given with [J] is written down automatically, giving money to someone you owe
    /// reduces your debt, and a creditor can forgive. It never blocks anything: it only reminds. The data lives on the host and is saved;
    /// the text for the notice board is replicated through CaveProgress.DebtText.
    /// </summary>
    public static class DebtBook
    {
        public static readonly List<DebtEntry> Entries = new List<DebtEntry>();
        const int MaxLines = 6;

        static string Key(ulong id) { var g = SaveSystem.GuidOf(id); return g ?? "client" + id; }

        static DebtEntry Find(string debtor, string creditor)
        {
            foreach (var e in Entries) if (e.debtor == debtor && e.creditor == creditor) return e;
            return null;
        }

        /// <summary>How much <paramref name="debtor"/> still owes <paramref name="creditor"/>.</summary>
        public static int Owed(ulong debtor, ulong creditor)
        {
            var e = Find(Key(debtor), Key(creditor));
            return e != null ? e.amount : 0;
        }

        /// <summary>Host: money went from the giver to the receiver. First it pays back what the giver owed the receiver; the rest is a new loan.</summary>
        public static void ServerLend(ulong giver, ulong receiver, int amount)
        {
            if (amount <= 0) return;
            string g = Key(giver), r = Key(receiver);
            var back = Find(g, r);
            if (back != null)
            {
                int paid = Math.Min(back.amount, amount);
                back.amount -= paid; amount -= paid;
                if (back.amount <= 0) Entries.Remove(back);
            }
            if (amount > 0)
            {
                var e = Find(r, g);
                if (e == null) { e = new DebtEntry { debtor = r, creditor = g, debtorName = PlayerAppearance.NameOf(receiver), creditorName = PlayerAppearance.NameOf(giver) }; Entries.Add(e); }
                e.amount += amount;
            }
            Refresh();
        }

        /// <summary>Host: the creditor forgives everything the debtor owes. Returns the forgiven amount (0 = nothing owed).</summary>
        public static int ServerForgive(ulong creditor, ulong debtor)
        {
            var e = Find(Key(debtor), Key(creditor));
            if (e == null) return 0;
            int n = e.amount;
            Entries.Remove(e);
            Refresh();
            return n;
        }

        /// <summary>Host: replace the book (campaign load; null clears it).</summary>
        public static void Load(List<DebtEntry> list)
        {
            Entries.Clear();
            if (list != null) foreach (var e in list) if (e != null && e.amount > 0) Entries.Add(e);
            Refresh();
        }

        /// <summary>Host: refresh the names of connected guests and rebuild the board text.</summary>
        public static void Refresh()
        {
            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsServer)
            {
                foreach (var c in nm.ConnectedClientsList)
                {
                    string k = Key(c.ClientId), n = PlayerAppearance.NameOf(c.ClientId);
                    foreach (var e in Entries)
                    {
                        if (e.debtor == k) e.debtorName = n;
                        if (e.creditor == k) e.creditorName = n;
                    }
                }
            }
            var prog = CaveProgress.Instance;
            if (prog == null || !prog.IsServer) return;
            var sb = new StringBuilder();
            int shown = 0;
            foreach (var e in Entries)
            {
                if (shown >= MaxLines) { sb.Append("...and more\n"); break; }
                sb.Append(e.debtorName).Append(" owes ").Append(e.creditorName).Append(" $").Append(e.amount).Append('\n');
                shown++;
            }
            string text = sb.ToString().TrimEnd('\n');
            if (text.Length > 440) text = text.Substring(0, 440);
            prog.DebtText.Value = new FixedString512Bytes(text);
        }
    }
}
