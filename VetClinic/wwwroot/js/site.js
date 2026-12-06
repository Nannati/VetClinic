// Small helpers used on several pages (jQuery).

$(function () {
    // Forms marked with data-auto-submit reload as soon as a choice changes,
    // e.g. the booking page shows new free times when the date changes.
    $("form[data-auto-submit]").on("change", "select, input", function () {
        this.form.submit();
    });

    // Forms marked with data-confirm ask before they are sent.
    $("form[data-confirm]").on("submit", function (e) {
        if (!confirm($(this).data("confirm"))) {
            e.preventDefault();
        }
    });
});
