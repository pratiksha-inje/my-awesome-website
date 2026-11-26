import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { CheckoutComponent } from './checkout.component';

describe('Checkout delivery details', () => {
  it('requires recipient, street, city, and six-digit PIN code', () => {
    TestBed.configureTestingModule({
      imports: [CheckoutComponent],
      providers: [provideRouter([]), provideHttpClient()]
    });
    const form = TestBed.createComponent(CheckoutComponent).componentInstance.form;
    expect(form.invalid).toBeTrue();
    form.setValue({ recipient: 'Test Recipient', address: '1 Test Street', city: 'Pune', postalCode: '4110', placeOfSupply: '27' });
    expect(form.invalid).toBeTrue();
    form.controls.postalCode.setValue('411001');
    expect(form.valid).toBeTrue();
  });
});
