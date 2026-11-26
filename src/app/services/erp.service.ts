import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';

export interface Organization { id: number; name: string; paymentTermsDays: number; }
export interface Credit { creditLimit: number; creditExposure: number; availableCredit: number; paymentTermsDays: number; }
export interface ContractProduct { id: number; name: string; stock: number; contractPrice: number; minimumQuantity: number; packSize: number; taxRate: number; hsnCode: string; }
export interface BusinessOrder { id: number; organizationId: number; status: string; totalAmount: number; }
export interface BusinessOrderDetail { order: BusinessOrder; invoice: Invoice; }
export interface Invoice { id: number; salesOrderId: number; invoiceNumber: string; totalAmount: number; amountPaid: number; dueDate: string; status: string; }
export interface Account { id: number; code: string; name: string; type: string; parentId: number | null; }
export interface JournalLine { accountId: number; debit: number; credit: number; taxCode?: string; }
export interface Journal { id: number; entryDate: string; description: string; lines: JournalLine[]; }
export interface TrialRow { code: string; name: string; type: string; debit: number; credit: number; }
export interface Trial { accounts: TrialRow[]; debits: number; credits: number; }
export interface ProfitLoss { revenue: number; expenses: number; profit: number; }
export interface BalanceSheet { assets: number; liabilities: number; equity: number; currentEarnings: number; }
export interface Gst { output: number; input: number; payable: number; }

@Injectable({ providedIn: 'root' })
export class ErpService {
  private readonly http = inject(HttpClient);
  organizations() { return this.http.get<Organization[]>('/api/b2b/organizations'); }
  credit(id: number) { return this.http.get<Credit>('/api/b2b/credit-status/' + id); }
  products(id: number) { return this.http.get<ContractProduct[]>('/api/b2b/price-list/' + id); }
  invoices(id: number) { return this.http.get<Invoice[]>('/api/b2b/invoices', { params: { orgId: id } }); }
  orders(id: number) { return this.http.get<BusinessOrder[]>('/api/b2b/orders', { params: { orgId: id } }); }
  order(id: number) { return this.http.get<BusinessOrderDetail>('/api/b2b/orders/' + id); }
  placeOrder(organizationId: number, address: string, placeOfSupply: string, items: { productId: number; quantity: number }[], requestId: string) {
    return this.http.post<BusinessOrder>('/api/b2b/orders', { organizationId, address, placeOfSupply, items, requestId });
  }
  accounts() { return this.http.get<Account[]>('/api/accounting/accounts'); }
  journals(from: string, to: string) { return this.http.get<Journal[]>('/api/accounting/journal-entries', { params: this.range(from, to) }); }
  trial(from: string, to: string) { return this.http.get<Trial>('/api/accounting/trial-balance', { params: this.range(from, to) }); }
  profit(from: string, to: string) { return this.http.get<ProfitLoss>('/api/accounting/profit-loss', { params: this.range(from, to) }); }
  balance(to: string) { return this.http.get<BalanceSheet>('/api/accounting/balance-sheet', { params: { asOf: to + 'T23:59:59.999Z' } }); }
  gst(from: string, to: string) { return this.http.get<Gst>('/api/accounting/gst-summary', { params: this.range(from, to) }); }
  post(description: string, date: string, lines: JournalLine[], referenceId: string) {
    return this.http.post('/api/accounting/journal-entries', {
      entryDate: date + 'T00:00:00Z', referenceType: 'Manual', referenceId, description, lines
    });
  }
  private range(from: string, to: string) { return new HttpParams().set('from', from + 'T00:00:00Z').set('to', to + 'T23:59:59.999Z'); }
}
