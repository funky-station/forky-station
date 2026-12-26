funky-fpt-ui-printer-title = FPT printer
funky-fpt-ui-computer-title = Financial penalty computer
funky-fpt-ui-screen-header = OUTSTANDING FINES
funky-fpt-ui-serial = VALUE STORED - S/N {$serial}
funky-fpt-ui-stored = {$amount}N$
funky-fpt-ui-owed = {$amount}N$
funky-fpt-ui-no-signal = NO SERVER CONNECTION
funky-fpt-ui-confirm = PRESS AGAIN TO CANCEL FINE

funky-fpt-ui-new-header = ISSUE FPT
funky-fpt-ui-new-desc = Fill out and print a ticket.
funky-fpt-ui-new-key = NEW
funky-fpt-ui-earnings-header = PRINT EARNINGS
funky-fpt-ui-earnings-desc = Redeem the receipt at an ATM.
funky-fpt-ui-earnings-key = PRT
funky-fpt-ui-status-header = FPT STATUS
funky-fpt-ui-status-desc = Tickets issued by this printer.
funky-fpt-ui-status-key = LOG

funky-fpt-ui-name = NAME
funky-fpt-ui-fine = AMOUNT (N$)
funky-fpt-ui-reason = REASON
funky-fpt-ui-form-incomplete = All fields required.
funky-fpt-ui-form-ready = Ready to print.
funky-fpt-ui-submit-key = PRT
funky-fpt-ui-back-key = BCK
funky-fpt-ui-cancel-key = CNL
funky-fpt-ui-sure-key = YES?

funky-fpt-ui-empty = No tickets on file.
funky-fpt-ui-unpaid = UNPAID
funky-fpt-ui-overdue = OVERDUE
funky-fpt-ui-paid = PAID
funky-fpt-ui-cancelled = CANCELLED
funky-fpt-ui-amount = {$amount}N$
funky-fpt-ui-issued = Issued {$minutes ->
    [one] 1 minute
   *[other] {$minutes} minutes
} ago.
funky-fpt-ui-flavor-left = NT FINANCIAL PENALTY TICKET SYSTEM
funky-fpt-ui-flavor-right = NanoTrasen

funky-fpt-offline = No connection to FPT server.
funky-fpt-atm-no-account = Insert your bank card first.
funky-fpt-atm-closed = This fine is already closed.
funky-fpt-atm-poor = Insufficient funds.
funky-fpt-atm-paid = Paid {$amount}N$ fine.
funky-fpt-atm-redeemed = Deposited {$amount}N$.
funky-fpt-transaction-name = FPT system
funky-fpt-transaction-fine = Fine from printer {$serial}
funky-fpt-transaction-earnings = FPT earnings

funky-fpt-ticket-content =
    {"["}head=3]Financial Penalty Ticket[/head]
    {"["}bold]Name:[/bold] {$name}
    {"["}bold]Amount Fined:[/bold] {$amount}N$
    {"["}bold]Reason:[/bold] {$reason}

    This fine can be paid at a NanoTrasen ATM. Insert your bank card, followed by this ticket, to automatically deduct it from your savings. Any questions or criticism relating to this fine should be addressed to Internal Affairs.

    {"["}bolditalic]Failure to pay this fine within {$minutes} minutes of its issued time is a crime under NanoTrasen Colonial Law.[/bolditalic]

    {"["}italic]Issued at {$time} by FPT printer {$serial}.[/italic]

funky-fpt-receipt-content =
    {"["}head=3]Earnings Receipt[/head]
    {"["}bold]Value:[/bold] {$amount}N$

    This receipt can be redeemed at a NanoTrasen ATM. Insert your bank card and use this receipt on the machine to add its value to your savings.

    {"["}italic]Issued at {$time} by FPT printer {$serial}.[/italic]
