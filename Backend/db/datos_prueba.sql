-- Datos ficticios para el escenario EMP-PRUEBA. No modifica filas existentes.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF NOT EXISTS (SELECT 1 FROM dbo.EMPRESAS WHERE EMP_NIT = 'EMP-PRUEBA')
    INSERT dbo.EMPRESAS (EMP_NIT, EMP_NOMCOM, EMP_RAZOC, EMP_MES, EMP_ANO,
        EMP_PAIS, IMPU1SR, PAR_IVAANTERIOR, PAR_IVAACTUAL, PAR_FECHANUEVOIVA,
        PAR_TIPOCAMBIO, CANTDECIMALES, DECIMALPRECIO, CONCRE, TIPOPRECIO, LISTA,
        PATH_DOCELECTRONICOS, EMP_REGIMEN, EMP_USERNAME, EMP_REFWEB, EMP_NIT_FACE,
        EMP_DESMONEDAQUE, EMP_DESMONEDADOL)
    VALUES ('EMP-PRUEBA', 'Empresa de prueba', 'Empresa de prueba', 12, 2026,
        'GT', 'S', 12, 12, '20200101', 7.80, 2, 2, 'CON', 'P', '',
        '', '', '', '', '', 'Quetzales', 'Dolares');

IF NOT EXISTS (SELECT 1 FROM dbo.Bodegas WHERE EMP_NIT = 'EMP-PRUEBA' AND CODBODEGA = 'BOD01')
    INSERT dbo.Bodegas (EMP_NIT, CODBODEGA, DESBODEGA)
    VALUES ('EMP-PRUEBA', 'BOD01', 'Bodega de prueba');

IF NOT EXISTS (SELECT 1 FROM dbo.Tipodocumentos WHERE EMP_NIT = 'EMP-PRUEBA' AND CODDOC = 'COT')
    INSERT dbo.Tipodocumentos (EMP_NIT, CODDOC, DESDOC, TIPOTRAN, CORRELATIVO,
        BODEGASALIDA, TIPODOC, MAXIMOPRODUCTOS, PAR_PORDEFAULTFAC, PAR_PORMAXIMOFAC,
        PRIMERO, AFECTAIVA, INTERFASEIVA, TIPOCORRE, VERIFICACORRELATIVO,
        TD_CONCRE, TD_NOHABILITADO, TD_VALIDA_MONTO_CF)
    VALUES ('EMP-PRUEBA', 'COT', 'Proforma de prueba', 'SAL', 1,
        'BOD01', 'COT', 100, 0, 20, 1, 1, 0, 'N', 1, 'CON', 0, 1);

INSERT dbo.Vendedores (EMP_NIT, CODVEN, NOMVEN, NOHABILITADOVEN)
SELECT 'EMP-PRUEBA', v.Codigo, v.Nombre, 0
FROM (VALUES (1, 'Vendedor de prueba 1'), (2, 'Vendedor de prueba 2')) v(Codigo, Nombre)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Vendedores x WHERE x.EMP_NIT = 'EMP-PRUEBA' AND x.CODVEN = v.Codigo);

INSERT dbo.Clientes (EMP_NIT, NITCLIE, NOMCLIE, DIRCLIE, NITFACTURA, NOMFAC,
    TIPOCLIE, CODVEN, LIMITECREDITO, DIASCREDITO, IMPUESTO1, LISTA, DESCUENTO)
SELECT 'EMP-PRUEBA', c.Nit, c.Nombre, 'Direccion de prueba', c.NitFactura, c.Nombre,
    'P', c.Vendedor, c.Limite, c.Dias, c.Impuesto, '', 0
FROM (VALUES
    ('CLIE-IMP1', 'Cliente impuesto 1', '10000001', 1, 0, 0, 5),
    ('CLIE-CRED', 'Cliente credito', '10000002', 2, 10000, 30, 0),
    ('CLIE-CF', 'Consumidor final', 'CF', 1, 0, 0, 0)
) c(Nit, Nombre, NitFactura, Vendedor, Limite, Dias, Impuesto)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Clientes x WHERE x.EMP_NIT = 'EMP-PRUEBA' AND x.NITCLIE = c.Nit);

INSERT dbo.Medidas (EMP_NIT, CODMEDIDA, DESMEDIDA, DECIMALES)
SELECT 'EMP-PRUEBA', m.Codigo, m.Nombre, 2
FROM (VALUES ('UND', 'Unidad'), ('CAJA', 'Caja de 12 unidades')) m(Codigo, Nombre)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Medidas x WHERE x.EMP_NIT = 'EMP-PRUEBA' AND x.CODMEDIDA = m.Codigo);

INSERT dbo.Productos (EMP_NIT, CODPROD, DESPROD, CODMEDIDAINV, CODMEDIDACOM,
    TIPOPROD, CLASEPROD, PRODTIPOCAMBIO, NOHABILITADO, PORDESCUMAXIMO,
    PORCENTAJEIVA, PRODEXENTO, CANTIDADDECIMAL)
SELECT 'EMP-PRUEBA', p.Codigo, p.Nombre, 'UND', 'UND', 'P', 'P', 0, 0,
    p.Descuento, p.Iva, CASE WHEN p.Iva = 0 THEN 1 ELSE 0 END, 2
FROM (VALUES
    ('PROD01', 'Producto 01', 10, 12), ('PROD02', 'Producto 02', 15, 12),
    ('PROD03', 'Producto 03', 20, 12), ('PROD04', 'Producto 04', 5, 12),
    ('PROD05', 'Producto 05', 0, 12), ('PROD06', 'Producto exento 06', 10, 0),
    ('PROD07', 'Producto exento 07', 15, 0), ('PROD08', 'Producto 08', 20, 12),
    ('PROD09', 'Producto 09', 10, 12), ('PROD10', 'Producto 10', 5, 12)
) p(Codigo, Nombre, Descuento, Iva)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Productos x WHERE x.EMP_NIT = 'EMP-PRUEBA' AND x.CODPROD = p.Codigo);

INSERT dbo.Precios (EMP_NIT, CODPROD, CODMEDIDA, EQUIVALE, COSTO, PRECIO,
    MAYORISTA, ESPECIAL, ESCALA, OFERTA, PRECIOFIN, VENTAMEDIDA)
SELECT 'EMP-PRUEBA', p.Codigo, p.Medida, p.Equivalencia, p.Costo, p.Precio,
    p.Precio, p.Precio, p.Precio, p.Precio, p.Precio, 1
FROM (VALUES
    ('PROD01', 'UND', 1, 50, 100), ('PROD01', 'CAJA', 12, 600, 1200),
    ('PROD02', 'UND', 1, 25, 50), ('PROD03', 'UND', 1, 40, 80),
    ('PROD04', 'UND', 1, 15, 30), ('PROD05', 'UND', 1, 10, 20),
    ('PROD06', 'UND', 1, 30, 60), ('PROD07', 'UND', 1, 35, 70),
    ('PROD08', 'UND', 1, 45, 90), ('PROD09', 'UND', 1, 55, 110),
    ('PROD10', 'UND', 1, 60, 120)
) p(Codigo, Medida, Equivalencia, Costo, Precio)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Precios x WHERE x.EMP_NIT = 'EMP-PRUEBA'
    AND x.CODPROD = p.Codigo AND x.CODMEDIDA = p.Medida);

COMMIT TRANSACTION;
PRINT 'Datos de prueba cargados; las filas existentes se conservaron.';
