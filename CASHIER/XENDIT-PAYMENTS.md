# POS GCash and Maya payments

Configure `XENDIT_SECRET_KEY` as an environment variable on the trusted cashier
computer, then restart the POS. Start with a Xendit test secret key. Enable
GCash and Maya in the same Xendit account before testing live payments. Never
commit the key or distribute it in the executable or application configuration.

The secret key needs Money-in **Write** permission in Settings > Developers >
API Keys in the matching Test/Live mode. A key may successfully read invoices
while creation fails with HTTP 403 / REQUEST_FORBIDDEN_ERROR. That permission
must be changed in the Xendit dashboard; changing payment amounts or supplying a
manual reference number cannot fix it. The POS reads the latest Windows user
environment setting on each request, with process environment as a fallback.

## Split cash and online payment

- Cash first: enter the cash portion in Amount Input and press Enter, or click
  Online Payment to save that cash portion before opening the online form.
- Online first: open Online Payment, enter only the wallet portion in Amount to
  pay, complete Xendit checkout, and click Check payment. Enter the remaining cash
  in Amount Input and press Enter or click the sale total to finish checkout.
- Both portions appear separately on the receipt and the mode reads Cash + Online.
  Typed cash is credited only after it is saved. Online money is credited only
  after Xendit verifies payment and the payment record is saved.
- Recorded payments lock cart changes, discounts, cancellation and holding the
  sale until checkout finishes. Cash change is preserved separately from the
  amounts applied to the sale.

Ordinary VAT-inclusive sales retain their full item total. VAT is removed only
for VAT-exempt sales; configured discounts are applied to the VAT-exclusive base.

Run `tests/Verify-PosSplitPayments.ps1` with Windows PowerShell in STA mode after
building to `bin/PaymentVerification`. This checks real form calculations and
receipt rendering without writing sales or payments to the database.

Select GCash or Maya and click Check out. Complete the hosted Xendit checkout
in the browser, then click Check payment. Only a matching PHP invoice with
PAID or SETTLED status and the exact paid amount is recorded as Completed.
Maya uses Xendit's PAYMAYA channel code. Exit expires an unpaid invoice before
closing; an invoice already paid must be checked and saved instead.

Pending invoice details are stored under the current Windows user's
LocalAppData/CodeNect/Xendit directory, scoped by account, branch and transaction.
Reopening the same transaction restores the invoice. Completed invoice references
are serialized and deduplicated when saved to the payments table.

Validation before rollout:

- Test successful GCash and Maya payments using Xendit test mode.
- Check a pending payment; the POS balance must remain unchanged.
- Cancel an unpaid invoice and retry after expiration.
- Disconnect during verification or database saving, then retry Check payment.
- Reopen the same transaction with a pending invoice and verify recovery.

Known deployment limits: this desktop integration keeps the secret on the trusted
cashier computer and verifies payment on demand. A shared or untrusted client
deployment needs a server-side payment service and authenticated Xendit webhooks.
If invoice creation times out, reconcile the transaction in Xendit before retrying:
the provider may have created an invoice even when its response was not received.
Recovery also requires the POS to reopen the original transaction ID; restoring
the cart and payment totals after a full POS crash is outside this form's scope.

API contract: https://github.com/xendit/xendit-node/blob/master/docs/Invoice.md
