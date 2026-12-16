using BlogManager.Domain.Posts;

namespace BlogManager.Infrastructure.Persistence.Seed;

internal sealed record SeedPost(
    string AuthorEmail,
    string Title,
    string[] Tags,
    PostStatus Status,
    int DaysAgo,
    string Content);

internal static class SeedPosts
{
    public static readonly IReadOnlyList<SeedPost> All =
    [
        new(
            SeedUsers.WriterEmail,
            "Designing Ledgers That Never Lose a Cent",
            ["engineering", "accounting", "payments"],
            PostStatus.Published,
            1,
            """
            Every financial system eventually becomes a ledger, whether its authors planned for it or not. The question is whether it becomes a good one.

            ## Start with double entry

            Double-entry bookkeeping is five hundred years old and still the best error-detection scheme we have. Every movement of money is recorded twice: once where it leaves and once where it lands. If the two sides do not balance, something is wrong, and you know it immediately rather than at month end.

            In code this means a transfer is never a single row. It is a journal entry with at least two lines whose amounts sum to zero.

            ```sql
            insert into journal_lines (entry_id, account_id, amount_minor)
            values (:entry, :customer_wallet, -2500),
                   (:entry, :merchant_wallet,  2500);
            ```

            ## Never update, only append

            A ledger that allows updates is a ledger that allows history to be rewritten. Corrections should be new entries that reverse the old ones. Auditors love this, and so will you the first time you need to explain a balance from last March.

            > The balance is a cache. The journal is the truth.

            ## Store money as integers

            Floating point cannot represent most decimal fractions exactly. Store amounts in minor units (cents, pence) as 64-bit integers, and keep the currency next to every amount. Rounding should happen once, at a boundary you can name.

            ## Reconcile continuously

            Even a perfect internal ledger has to agree with the outside world: banks, card schemes, payment processors. Run reconciliation daily, alert on the first unexplained difference, and treat a silent mismatch as an incident.

            ## What good looks like

            - Every entry balances to zero.
            - Every balance can be rebuilt from the journal.
            - Every external statement reconciles, or has a named owner investigating why not.

            None of this is glamorous. All of it is what lets a finance team sleep at night.
            """),
        new(
            SeedUsers.AdminEmail,
            "What Instant Payments Mean for Small Merchants",
            ["payments", "fintech", "small-business"],
            PostStatus.Published,
            3,
            """
            For decades, a card payment took days to reach a merchant's bank account. Instant payment schemes collapse that wait to seconds, and the consequences for small businesses are larger than they first appear.

            ## Cash flow becomes a dashboard, not a forecast

            When settlement is instant, the balance you see is the balance you have. A café owner no longer needs to guess whether Friday's takings will clear before Monday's supplier invoice is due.

            ## Fees are under pressure

            Account-to-account payments skip the card networks entirely. That does not make them free, but it changes the negotiation. Merchants who once had no alternative to card fees now have one.

            ## Refunds and disputes are harder

            Card payments come with a mature dispute process. Instant transfers are closer to cash: once sent, they are gone. Merchants will need clear refund policies, and customers will need confidence that someone is accountable when things go wrong.

            > Speed is a feature until something goes wrong. Then it is a risk.

            ## What to do now

            1. Ask your payment provider which instant schemes they support.
            2. Check how refunds work before you switch.
            3. Reconcile daily; faster money means faster mistakes, too.
            """),
        new(
            SeedUsers.WriterEmail,
            "Why Idempotency Keys Matter in Payment APIs",
            ["engineering", "api-design", "payments"],
            PostStatus.Published,
            5,
            """
            Networks fail. Phones lose signal halfway through a request. Load balancers time out. When a client does not hear back from a payment API, it faces an uncomfortable question: did the payment happen or not?

            ## Retrying is not safe by default

            If the client simply retries a `POST /payments`, the customer may be charged twice. The fix is an idempotency key: a unique value the client generates once and sends with every attempt of the same operation.

            ```http
            POST /payments
            Idempotency-Key: 6f1c2e0a-8b7d-4c1e-9f2a-3d4b5c6d7e8f
            ```

            ## How the server should behave

            - The first request with a key is processed normally and its response is stored.
            - A repeat with the same key returns the stored response, without doing the work again.
            - A repeat with the same key but a different body is rejected, because it is a bug in the client.

            ## Where to store the keys

            Keys need to survive restarts, so they belong in the database, written in the same transaction as the payment itself. Expire them after a sensible window, such as 24 hours.

            Idempotency is one of those properties that costs little to build in early and a great deal to retrofit later.
            """),
        new(
            SeedUsers.AdminEmail,
            "Reading a Balance Sheet Like a Story",
            ["accounting", "guides"],
            PostStatus.Published,
            8,
            """
            A balance sheet looks like a wall of numbers, but it answers three plain questions: what does the business own, what does it owe, and what is left for the owners?

            ## Assets: what it owns

            Cash, money customers owe (receivables), stock, equipment. Read the order: the most liquid assets come first. A business with lots of assets but little cash may still struggle to pay its bills.

            ## Liabilities: what it owes

            Supplier invoices, loans, taxes due. Again, the order matters: current liabilities are due within a year. Compare them with current assets to see whether the business can meet its near-term obligations.

            ## Equity: what is left

            Assets minus liabilities. It is the owners' claim on the business, built up from money they put in and profits kept over time.

            > Assets = Liabilities + Equity. Always. If it does not balance, it is not a balance sheet.

            ## Reading it over time

            One balance sheet is a photograph. Two are a story. Look at how cash, debt and equity move between periods, and ask what decisions caused each change.
            """),
        new(
            SeedUsers.WriterEmail,
            "Inflation, Explained Without the Jargon",
            ["economics", "explainers"],
            PostStatus.Published,
            11,
            """
            Inflation means that, on average, prices are rising, so each unit of money buys a little less than it did before.

            ## Why it happens

            Broadly, prices rise when demand for goods and services grows faster than the economy's ability to supply them, or when the cost of producing them goes up, through energy, wages or materials.

            ## Why a little is considered healthy

            Most central banks aim for low, steady inflation of around two percent. Mild inflation encourages spending and investment rather than hoarding cash, and it gives the economy room to adjust wages and prices.

            ## Who loses, who wins

            - **Savers** holding cash lose purchasing power.
            - **Borrowers** with fixed-rate debt gain, because they repay with money worth less.
            - **People on fixed incomes** feel it most if their income does not rise with prices.

            ## What you can do

            Keep an emergency fund in cash, but do not keep everything there. Over long periods, diversified investments have historically outpaced inflation, although never without risk.
            """),
        new(
            SeedUsers.AdminEmail,
            "The Case for Boring Infrastructure",
            ["engineering", "opinion"],
            PostStatus.Published,
            14,
            """
            New tools are exciting. Production incidents at three in the morning are not. For systems that move money, boring technology is a feature.

            ## Known failure modes

            A relational database that has been in production for twenty years has failure modes that are documented, searchable and well understood. The newest datastore may be faster, but when it fails, you may be the first person to see that particular error.

            ## Innovation tokens

            Every team can afford a few bets on new technology. Spend them where they create real advantage for customers, not on the plumbing underneath.

            > Choose the technology your on-call engineer already knows how to fix.

            ## Boring is not the same as stale

            Boring infrastructure still gets upgraded, patched and monitored. The point is to change it deliberately, with a reason, rather than because something newer appeared.
            """),
        new(
            SeedUsers.WriterEmail,
            "Fraud Detection Is a People Problem Too",
            ["security", "fintech"],
            PostStatus.Published,
            18,
            """
            It is tempting to think fraud is solved by a good enough model. Models matter, but the hardest problems sit with the people around them.

            ## False positives have a cost

            Every legitimate payment blocked is a customer who was embarrassed at a checkout. Tune for that cost explicitly, not just for the fraud you catch.

            ## Analysts need context

            A risk score of 0.87 means little on its own. Show analysts why: the new device, the unusual amount, the first payment to this payee. Good tooling makes good decisions faster.

            ## Social engineering beats algorithms

            The fastest-growing fraud types persuade real customers to send money themselves. No transaction model can see the phone call that came first. Education, friction at the right moment and clear warnings matter as much as detection.

            ## Close the loop

            Feed confirmed outcomes back into rules and models. A system that never learns from its mistakes will keep making them.
            """),
        new(
            SeedUsers.AdminEmail,
            "A Field Guide to Open Banking APIs",
            ["open-banking", "api-design", "fintech"],
            PostStatus.Published,
            23,
            """
            Open banking lets customers share their bank data, and start payments, through regulated third parties. For developers, it is a set of APIs with some unusual rules.

            ## Consent comes first

            Every request is tied to a consent the customer gave explicitly, for a specific purpose and a limited time. Build your product around that consent lifecycle: creation, use, renewal and revocation.

            ## Two kinds of access

            - **Account information**: balances, transactions and account details, read-only.
            - **Payment initiation**: starting a payment from the customer's account, with their approval.

            ## Expect variation

            Even where a common standard exists, banks differ in response times, error formats and how strictly they follow the specification. An aggregation layer that normalises these differences is often worth its cost.

            ## Security is not optional

            Mutual TLS, signed requests and short-lived tokens are standard. Treat them as the baseline rather than an afterthought.
            """),
        new(
            SeedUsers.WriterEmail,
            "Budgeting for Irregular Income",
            ["personal-finance", "guides"],
            PostStatus.Published,
            29,
            """
            Most budgeting advice assumes the same salary arrives on the same day every month. Freelancers, contractors and seasonal workers need a different approach.

            ## Budget from your lowest month

            Look at the last twelve months and find your leanest one. Build your essential spending around that figure, not your average.

            ## Pay yourself a salary

            Put all income into a holding account, then transfer a fixed amount to your everyday account each month. Good months top up the buffer; lean months draw it down.

            ## Set taxes aside immediately

            If tax is not withheld at source, move a percentage of every payment into a separate account the day it arrives. It is not your money; it is the tax office's, held in trust.

            ## Build a bigger buffer

            Three months of expenses is common advice for salaried workers. With irregular income, aim for six.
            """),
        new(
            SeedUsers.AdminEmail,
            "The Quiet Arithmetic of Compound Interest",
            ["personal-finance", "investing"],
            PostStatus.Published,
            36,
            """
            Compound interest is simple to describe and surprisingly hard to feel. You earn a return not only on what you put in, but on the returns you have already earned.

            ## A small example

            Invest 1,000 at 5% a year. After one year you have 1,050. In the second year, you earn 5% on 1,050, not on 1,000. The difference looks trivial at first, then it doesn't.

            | Years | Value  |
            |-------|--------|
            | 10    | 1,629  |
            | 20    | 2,653  |
            | 30    | 4,322  |

            ## Time matters more than timing

            Starting ten years earlier often matters more than finding a slightly better return. The early years do the quiet work that the later years make visible.

            ## It works against you, too

            Credit card debt compounds in exactly the same way, at much higher rates. Paying it down is one of the most reliable returns available.
            """),
        new(
            SeedUsers.AdminEmail,
            "Notes on Stablecoin Reserves",
            ["crypto", "economics"],
            PostStatus.Draft,
            2,
            """
            A stablecoin is only as stable as the assets behind it. These notes collect the questions worth asking before trusting one.

            ## What backs it?

            Cash, short-term government debt, commercial paper or other crypto assets each carry different risks. The composition matters more than the headline claim.

            ## Who checks?

            An attestation is not an audit. Look for regular, independent reports and understand exactly what they cover.
            """),
        new(
            SeedUsers.WriterEmail,
            "Rewriting Our Reconciliation Job",
            ["engineering"],
            PostStatus.Draft,
            4,
            """
            Our nightly reconciliation job had grown to four thousand lines and one person who understood it. This draft records how we plan to replace it without missing a single day.

            ## Run both in parallel

            The new job will run alongside the old one for a month, and we will compare outputs line by line before switching.
            """),
    ];
}
