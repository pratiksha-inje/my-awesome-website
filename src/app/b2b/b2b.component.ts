import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { BusinessOrder, BusinessOrderDetail, ContractProduct, Credit, ErpService, Invoice, Organization } from '../services/erp.service';

@Component({
  standalone: true,
  imports: [CurrencyPipe, DatePipe, ReactiveFormsModule],
  templateUrl: './b2b.component.html'
})
export class B2BComponent {
  private readonly api = inject(ErpService);
  private requestId = crypto.randomUUID();
  readonly organizations = signal<Organization[]>([]);
  readonly organization = signal(0);
  readonly credit = signal<Credit | null>(null);
  readonly products = signal<ContractProduct[]>([]);
  readonly orders = signal<BusinessOrder[]>([]);
  readonly invoices = signal<Invoice[]>([]);
  readonly detail = signal<BusinessOrderDetail | null>(null);
  readonly quantities = signal<Record<number, number>>({});
  readonly busy = signal(false);
  readonly error = signal('');
  readonly status = signal('');
  readonly form = inject(FormBuilder).nonNullable.group({
    address: ['', [Validators.required, Validators.maxLength(400)]],
    placeOfSupply: ['', [Validators.required, Validators.pattern(/^[0-9]{2}$/)]]
  });
  constructor() { void this.initialize(); }

  async initialize(): Promise<void> {
    this.busy.set(true);
    try {
      const organizations = await firstValueFrom(this.api.organizations());
      this.organizations.set(organizations);
      if (organizations.length) await this.select(organizations[0].id);
    } catch { this.error.set('Could not load your organizations.'); }
    finally { this.busy.set(false); }
  }

  async select(id: number): Promise<void> {
    this.organization.set(id);
    this.quantities.set({});
    this.detail.set(null);
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    try {
      const [credit, products, orders, invoices] = await Promise.all([
        firstValueFrom(this.api.credit(this.organization())), firstValueFrom(this.api.products(this.organization())),
        firstValueFrom(this.api.orders(this.organization())), firstValueFrom(this.api.invoices(this.organization()))
      ]);
      this.credit.set(credit); this.products.set(products); this.orders.set(orders); this.invoices.set(invoices);
    } catch { this.error.set('Could not load organization data.'); }
    finally { this.busy.set(false); }
  }

  changeOrganization(event: Event): void { void this.select(Number((event.target as HTMLSelectElement).value)); }
  quantity(event: Event, id: number): void {
    this.quantities.update(values => ({ ...values, [id]: Number((event.target as HTMLInputElement).value) }));
  }
  estimate(): number {
    return this.products().reduce((sum, product) => sum + (this.quantities()[product.id] || 0) *
      product.contractPrice * (1 + product.taxRate / 100), 0);
  }
  utilization(): number {
    const credit = this.credit();
    return credit?.creditLimit ? Math.min(100, credit.creditExposure / credit.creditLimit * 100) : 0;
  }

  async submit(): Promise<void> {
    if (this.busy()) return;
    this.form.markAllAsTouched();
    const selected = this.products().filter(product => (this.quantities()[product.id] || 0) !== 0);
    if (this.form.invalid || !selected.length || selected.some(product => {
      const qty = this.quantities()[product.id];
      return !Number.isInteger(qty) || qty < product.minimumQuantity || qty % product.packSize !== 0 || qty > product.stock;
    })) { this.error.set('Enter an address, a two-digit state code, and valid pack quantities.'); return; }
    this.busy.set(true); this.error.set(''); this.status.set('');
    try {
      const order = await firstValueFrom(this.api.placeOrder(this.organization(), this.form.controls.address.value,
        this.form.controls.placeOfSupply.value, selected.map(product => ({ productId: product.id, quantity: this.quantities()[product.id] })), this.requestId));
      this.requestId = crypto.randomUUID();
      this.status.set('Order #' + order.id + ' invoiced.');
      this.quantities.set({});
      await this.refresh();
    } catch (response: unknown) {
      const failure = response as { status?: number; error?: { title?: string } };
      this.error.set(failure.status === 409 ? 'Credit limit exceeded. Contact your organization approver.'
        : failure.error?.title ?? 'Could not place order.');
    } finally { this.busy.set(false); }
  }

  async showOrder(id: number): Promise<void> {
    try { this.detail.set(await firstValueFrom(this.api.order(id))); }
    catch { this.error.set('Could not load the invoice.'); }
  }
}
