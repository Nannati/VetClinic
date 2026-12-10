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

    // Eye buttons next to password fields show or hide the password.
    $("[data-toggle-password]").on("click", function () {
        var input = $($(this).data("toggle-password"));
        var show = input.attr("type") === "password";
        input.attr("type", show ? "text" : "password");
        $(this).find("i").toggleClass("bi-eye", !show).toggleClass("bi-eye-slash", show);
        $(this).attr("aria-label", show ? "Hide password" : "Show password");
    });

    // Buttons with data-copy="#input-id" copy that input's text to the clipboard.
    $("[data-copy]").on("click", function () {
        var button = $(this);
        navigator.clipboard.writeText($(button.data("copy")).val()).then(function () {
            button.text("Copied");
        });
    });
});
