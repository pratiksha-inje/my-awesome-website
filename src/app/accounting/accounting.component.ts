import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { Account, BalanceSheet, ErpService, Gst, Journal, JournalLine, ProfitLoss, Trial } from '../services/erp.service';

@Component({
  standalone: true,
  imports: [CurrencyPipe, DatePipe, ReactiveFormsModule],
  templateUrl: './accounting.component.html'
})
export class AccountingComponent {
  private readonly api = inject(ErpService);
  private readonly fb = inject(FormBuilder);
  readonly accounts = signal<Account[]>([]);
  readonly journals = signal<Journal[]>([]);
  readonly trial = signal<Trial | null>(null);
  readonly profit = signal<ProfitLoss | null>(null);
  readonly balance = signal<BalanceSheet | null>(null);
  readonly gst = signal<Gst | null>(null);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly status = signal('');
  readonly range = this.fb.nonNullable.group({ from: new Date().getFullYear() + '-01-01', to: new Date().toISOString().slice(0, 10) });
  readonly form = this.fb.nonNullable.group({
    description: ['', [Validators.required, Validators.maxLength(400)]],
    date: [new Date().toISOString().slice(0, 10), Validators.required]
  });
  readonly lines = this.fb.array([this.line(), this.line()]);
  private reference = crypto.randomUUID();

  constructor() { void this.load(); }
  private line() {
    return this.fb.nonNullable.group({
      accountId: [0, Validators.min(1)], debit: [0, Validators.min(0)], credit: [0, Validators.min(0)]
    });
  }
  addLine(): void { if (this.lines.length < 100) this.lines.push(this.line()); }
  removeLine(index: number): void { if (this.lines.length > 2) this.lines.removeAt(index); }
  debits(): number { return this.lines.getRawValue().reduce((sum, line) => sum + line.debit, 0); }
  credits(): number { return this.lines.getRawValue().reduce((sum, line) => sum + line.credit, 0); }

  async load(): Promise<void> {
    const { from, to } = this.range.getRawValue();
    if (!from || !to || from > to) { this.error.set('Select a valid date range.'); return; }
    this.busy.set(true); this.error.set('');
    try {
      const [accounts, journals, trial, profit, balance, gst] = await Promise.all([
        firstValueFrom(this.api.accounts()), firstValueFrom(this.api.journals(from, to)),
        firstValueFrom(this.api.trial(from, to)), firstValueFrom(this.api.profit(from, to)),
        firstValueFrom(this.api.balance(to)), firstValueFrom(this.api.gst(from, to))
      ]);
      this.accounts.set(accounts); this.journals.set(journals); this.trial.set(trial);
      this.profit.set(profit); this.balance.set(balance); this.gst.set(gst);
    } catch { this.error.set('Could not load accounting reports.'); }
    finally { this.busy.set(false); }
  }

  async post(): Promise<void> {
    if (this.busy()) return;
    const lines: JournalLine[] = this.lines.getRawValue();
    if (this.form.invalid || this.lines.invalid || !this.debits() ||
        Math.abs(this.debits() - this.credits()) > .001 ||
        lines.some(line => (line.debit === 0) === (line.credit === 0))) {
      this.error.set('Choose accounts and enter balanced debit and credit amounts.'); return;
    }
    this.busy.set(true); this.error.set(''); this.status.set('');
    try {
      await firstValueFrom(this.api.post(this.form.controls.description.value, this.form.controls.date.value, lines, this.reference));
      this.reference = crypto.randomUUID();
      this.lines.clear(); this.lines.push(this.line()); this.lines.push(this.line());
      this.form.controls.description.reset();
      this.status.set('Journal posted.');
      await this.load();
    } catch { this.error.set('Could not post the journal. Check values and retry.'); }
    finally { this.busy.set(false); }
  }


  exportProfit(): void {
    const report = this.profit();
    if (report) this.exportRows('profit-loss', [['Revenue', report.revenue], ['Expenses', report.expenses], ['Profit', report.profit]]);
  }
  exportBalance(): void {
    const report = this.balance();
    if (report) this.exportRows('balance-sheet', [['Assets', report.assets], ['Liabilities', report.liabilities],
      ['Equity', report.equity], ['Current earnings', report.currentEarnings]]);
  }
  private exportRows(name: string, rows: (string | number)[][]): void {
    const csv = [['Metric', 'Amount'], ...rows].map(row => row.map(value =>
      '"' + String(value).replace(/"/g, '""').replace(/^[=+@-]/, "'$&") + '"').join(',')).join('\r\n');
    const url = URL.createObjectURL(new Blob([csv], { type: 'text/csv;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url; link.download = name + '.csv'; link.click();
    URL.revokeObjectURL(url);
  }

  exportTrial(): void {
    const trial = this.trial();
    if (!trial) return;
    const cell = (value: string | number) => '"' + String(value).replace(/"/g, '""').replace(/^[=+@-]/, "'$&") + '"';
    const rows = [['Code', 'Account', 'Type', 'Debit', 'Credit'],
      ...trial.accounts.map(row => [row.code, row.name, row.type, row.debit, row.credit]),
      ['', 'Totals', '', trial.debits, trial.credits]];
    const url = URL.createObjectURL(new Blob([rows.map(row => row.map(cell).join(',')).join('\r\n')], { type: 'text/csv;charset=utf-8' }));
    const link = document.createElement('a'); link.href = url; link.download = 'trial-balance.csv'; link.click();
    URL.revokeObjectURL(url);
  }
}
