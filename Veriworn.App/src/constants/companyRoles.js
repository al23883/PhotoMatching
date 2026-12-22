// The roles someone can have in a company (CompanyRole in the API). Site administrators have full access to every company
// without one.
export const companyRoles = [
  { value: 'CompanyAdmin', label: 'Company Admin', can: 'also the company’s settings and members' },
  { value: 'User', label: 'User', can: 'shirts, libraries and reports' },
]

export const roleLabel = (role) => companyRoles.find((r) => r.value === role)?.label || role
