funky-fpt-ui-printer-title = FPT printer
funky-fpt-ui-computer-title = Financial penalty computer
funky-fpt-ui-serial = Serial number: {$serial}
funky-fpt-ui-stored = Value stored: {$amount}N$
funky-fpt-ui-stored-unknown = Value stored: ---
funky-fpt-ui-print-ticket = Print FPT
funky-fpt-ui-print-earnings = Print earnings
funky-fpt-ui-status = FPT status
funky-fpt-ui-name = Name:
funky-fpt-ui-fine = Amount fined (N$):
funky-fpt-ui-reason = Reason:
funky-fpt-ui-back = Back
funky-fpt-ui-cancel = Cancel
funky-fpt-ui-sure = Sure?
funky-fpt-ui-overdue = OVERDUE
funky-fpt-ui-paid = Paid
funky-fpt-ui-cancelled = Cancelled
funky-fpt-ui-amount = {$amount}N$
funky-fpt-ui-issued = Issued {$minutes ->
[one] 1 minute
*[other] {$minutes} minutes
} ago.
funky-fpt-ui-footer = NT FINANCIAL PENALTY TICKET SYSTEM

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
