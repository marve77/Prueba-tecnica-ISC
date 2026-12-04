const apiBaseUrl = String.fromEnvironment('API_BASE_URL',
    defaultValue: 'http://localhost:5000');
const empresa = String.fromEnvironment('EMPRESA', defaultValue: 'EMP-PRUEBA');
const usuario = String.fromEnvironment('USUARIO', defaultValue: 'EVALUADOR');
const anio = int.fromEnvironment('ANIO', defaultValue: 2026);
const mes = int.fromEnvironment('MES', defaultValue: 12);
