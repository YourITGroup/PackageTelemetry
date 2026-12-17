// Lit prints a dev-mode banner once per test file; it says nothing about the code under test.
((globalThis as { litIssuedWarnings?: Set<string> }).litIssuedWarnings ??= new Set()).add('dev-mode');

/**
 * happy-dom has no ElementInternals, and UUI controls call `attachInternals()` in their constructor.
 * This stub lets them construct and render.
 */
if (!('attachInternals' in HTMLElement.prototype)) {
    Object.defineProperty(HTMLElement.prototype, 'attachInternals', {
        configurable: true,
        value(): Partial<ElementInternals> {
            return {
                form: null,
                labels: [] as unknown as NodeList,
                states: new Set() as unknown as CustomStateSet,
                validationMessage: '',
                willValidate: true,
                validity: { valid: true } as ValidityState,
                setFormValue() {},
                setValidity() {},
                checkValidity: () => true,
                reportValidity: () => true,
            };
        },
    });
}

/**
 * happy-dom has no SVGAElement, and the backoffice router's window click handler tests
 * `instanceof SVGAElement` on every click.
 */
if (!('SVGAElement' in globalThis)) {
    (globalThis as Record<string, unknown>).SVGAElement = class SVGAElement {};
}
