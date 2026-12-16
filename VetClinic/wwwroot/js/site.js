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

    // Home page: Services, Our Vets and Hours are sections of the same page, so the
    // underline in the top bar follows the section you are looking at while you scroll.
    var sections = $("#services, #vets, #hours");
    var menuLinks = $(".nav-centered .nav-link");
    if (sections.length && menuLinks.length) {
        var markCurrentSection = function () {
            var line = window.scrollY + 120; // just below the top bar
            var current = "";               // "" = the top of the page, so "Home"
            sections.each(function () {
                if ($(this).offset().top <= line) {
                    current = this.id;
                }
            });
            // At the very bottom the last section counts, even if it is short.
            if (window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 2) {
                current = sections.last().attr("id");
            }
            menuLinks.each(function () {
                $(this).toggleClass("active", this.hash.replace("#", "") === current);
            });
        };
        $(window).on("scroll", markCurrentSection);
        markCurrentSection();
    }
});
