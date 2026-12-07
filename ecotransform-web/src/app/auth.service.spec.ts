import { claveSegura } from './auth.service';

describe('claveSegura', () => {
  it('acepta una clave con mayúscula, minúscula, número y símbolo', () => {
    expect(claveSegura('Segura#2026a')).toBe(true);
  });

  it.each([
    ['muy corta', 'Ab1!'],
    ['sin mayúscula', 'segura#2026a'],
    ['sin minúscula', 'SEGURA#2026A'],
    ['sin número', 'Segura#Clave'],
    ['sin símbolo', 'Segura2026ab'],
    ['vacía', ''],
  ])('rechaza una clave %s', (_motivo, clave) => {
    expect(claveSegura(clave)).toBe(false);
  });
});
