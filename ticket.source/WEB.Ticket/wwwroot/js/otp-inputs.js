(function () {
    'use strict';

    function getInputs(target) {
        if (!(target instanceof HTMLInputElement)) {
            return [];
        }

        const group = target.closest('[data-otp-inputs]');
        return group ? Array.from(group.querySelectorAll('input')) : [];
    }

    function focusInput(input) {
        input.focus({ preventScroll: true });
        input.select();
    }

    document.addEventListener('input', event => {
        const inputs = getInputs(event.target);
        const index = inputs.indexOf(event.target);
        if (index < 0 || event.isComposing) {
            return;
        }

        const input = inputs[index];
        const digits = input.value.replace(/\D/g, '');
        input.value = digits.slice(0, 1);

        if (event.inputType?.startsWith('delete')) {
            if (!input.value && index > 0) {
                focusInput(inputs[index - 1]);
            }
            return;
        }

        if (digits) {
            const start = digits.length >= inputs.length ? 0 : index;
            const code = digits.slice(0, inputs.length - start);
            code.split('').forEach((digit, offset) => {
                inputs[start + offset].value = digit;
            });
            focusInput(inputs[Math.min(start + code.length, inputs.length - 1)]);
        }
    });

    document.addEventListener('keydown', event => {
        const inputs = getInputs(event.target);
        const index = inputs.indexOf(event.target);
        if (index < 0 || event.isComposing) {
            return;
        }

        if ((event.key === 'Backspace' || event.key === 'Delete') && !inputs[index].value && index > 0) {
            event.preventDefault();
            focusInput(inputs[index - 1]);
        } else if (event.key === 'ArrowLeft' && index > 0) {
            event.preventDefault();
            focusInput(inputs[index - 1]);
        } else if (event.key === 'ArrowRight' && index < inputs.length - 1) {
            event.preventDefault();
            focusInput(inputs[index + 1]);
        }
    });

    document.addEventListener('paste', event => {
        const inputs = getInputs(event.target);
        if (!inputs.length) {
            return;
        }

        event.preventDefault();
        const digits = event.clipboardData.getData('text').replace(/\D/g, '').slice(0, inputs.length);
        if (digits) {
            event.target.value = digits;
            event.target.dispatchEvent(new InputEvent('input', { bubbles: true, inputType: 'insertFromPaste' }));
        }
    });

    document.addEventListener('focusin', event => {
        if (getInputs(event.target).length) {
            event.target.select();
        }
    });
})();
