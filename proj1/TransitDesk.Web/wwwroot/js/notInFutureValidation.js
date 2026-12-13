$.validator.addMethod("notinfuture", function (value, element) {
    return this.optional(element) || new Date(value) <= new Date();
});

$.validator.unobtrusive.adapters.addBool("notinfuture");