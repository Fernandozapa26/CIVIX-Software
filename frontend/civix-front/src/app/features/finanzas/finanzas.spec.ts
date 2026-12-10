import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { Finanzas } from './finanzas';

describe('Finanzas', () => {
  let component: Finanzas;
  let fixture: ComponentFixture<Finanzas>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Finanzas],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(Finanzas);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('calcula el IVA del 19 % sobre el valor antes de IVA', () => {
    component.formGasto.controls.valorBase.setValue(100000);
    component.calcularIva();

    expect(component.formGasto.controls.valorIva.value).toBe(19000);
    expect(component.totalFormularioGasto()).toBe(119000);
  });

  it('sin factura del proveedor, bloquea el número del soporte y deja de exigirlo', () => {
    component.abrirGasto();
    const numero = component.formGasto.controls.numeroSoporte;
    expect(numero.hasError('required')).toBe(true);

    component.formGasto.controls.soporteInterno.setValue(true);
    component.actualizarCampoSoporte();

    expect(numero.disabled).toBe(true);
    expect(numero.value).toBe('');

    component.formGasto.controls.soporteInterno.setValue(false);
    component.actualizarCampoSoporte();

    expect(numero.enabled).toBe(true);
    expect(numero.hasError('required')).toBe(true);
  });
});
