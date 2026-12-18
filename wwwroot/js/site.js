document.addEventListener("submit", function (event) {
    if (!(event.target instanceof HTMLFormElement) || event.defaultPrevented) {
        return;
    }

    var form = event.target;

    if (form.dataset.submitting === "true") {
        event.preventDefault();
        return;
    }

    form.dataset.submitting = "true";
    form.setAttribute("aria-busy", "true");

    var submitter = event.submitter;
    if (!(submitter instanceof HTMLButtonElement)) {
        submitter = form.querySelector('button[type="submit"], button:not([type])');
    }

    if (submitter instanceof HTMLButtonElement) {
        submitter.dataset.originalContent = submitter.innerHTML;
        submitter.disabled = true;

        var spinner = document.createElement("span");
        spinner.className = "spinner-border spinner-border-sm me-2";
        spinner.setAttribute("aria-hidden", "true");
        submitter.replaceChildren(spinner, document.createTextNode("Please wait..."));
    }
});

window.addEventListener("pageshow", function () {
    document.querySelectorAll('form[aria-busy="true"]').forEach(function (form) {
        form.removeAttribute("aria-busy");
        delete form.dataset.submitting;

        form.querySelectorAll("button[data-original-content]").forEach(function (button) {
            button.innerHTML = button.dataset.originalContent;
            button.disabled = false;
            delete button.dataset.originalContent;
        });
    });
});
