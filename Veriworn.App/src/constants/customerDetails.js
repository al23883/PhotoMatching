// The customer's details, all of which must be filled in before a shirt moves past step 1, in the order the form shows
// them. name: how it's named in "Missing: …" messages. max: the database's column size.
export const CUSTOMER_FIELDS = [
  { key: 'firstName', label: 'First Name', name: 'customer’s first name', icon: 'person', type: 'text', max: 100 },
  { key: 'surname', label: 'Surname', name: 'customer’s surname', icon: 'badge', type: 'text', max: 100 },
  { key: 'email', label: 'Email Address', name: 'customer’s email address', icon: 'mail', type: 'email', max: 256 },
  { key: 'phone', label: 'Phone Number', name: 'customer’s phone number', icon: 'call', type: 'tel', max: 30 },
  { key: 'address', label: 'Address', name: 'customer’s address', icon: 'home', type: 'textarea', max: 500, area: true },
]

/** The names of the details that are blank in a customer or form. */
export const missingCustomer = (customer) => CUSTOMER_FIELDS.filter((f) => !String(customer?.[f.key] ?? '').trim()).map((f) => f.name)
