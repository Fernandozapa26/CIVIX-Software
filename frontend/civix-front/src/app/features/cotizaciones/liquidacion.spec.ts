import { liquidarCotizacion } from './cotizaciones.service';

/** Mismos casos que CalculadoraCotizacionTests del backend: el formulario y la API deben coincidir. */
describe('liquidarCotizacion', () => {
  const items = [{ cantidad: 10, precioUnitario: 100000 }];
  const condiciones = {
    porcentajeAdministracion: 10,
    porcentajeImprevistos: 5,
    porcentajeUtilidad: 5,
    porcentajeIva: 19,
    porcentajeRetencion: 0,
    baseMinimaRetencion: 523740,
  };

  it('en obra con AIU liquida el IVA solo sobre la utilidad', () => {
    const l = liquidarCotizacion(items, { ...condiciones, tipoContrato: 'Obra con AIU' });

    expect(l.subtotalAntesIva).toBe(1200000);
    expect(l.baseIva).toBe(50000);
    expect(l.valorIva).toBe(9500);
    expect(l.total).toBe(1209500);
  });

  it('en suministro o servicio liquida el IVA sobre todo el valor antes de IVA', () => {
    const l = liquidarCotizacion(items, { ...condiciones, tipoContrato: 'Suministro o servicio' });

    expect(l.valorIva).toBe(228000);
    expect(l.total).toBe(1428000);
  });

  it('estima la retención y el valor neto cuando supera la base mínima', () => {
    const l = liquidarCotizacion(items, {
      ...condiciones,
      tipoContrato: 'Obra con AIU',
      porcentajeRetencion: 2,
    });

    expect(l.valorRetencion).toBe(24000);
    expect(l.valorNeto).toBe(1185500);
  });
});
