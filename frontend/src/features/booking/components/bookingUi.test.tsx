import { renderToStaticMarkup } from 'react-dom/server'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it } from 'vitest'
import { ApiClientError } from '../../../shared/api/apiClient'
import { errorText } from './bookingHelpers'
import { ErrorNotice } from './bookingUi'

function renderError(status: number) {
  return renderToStaticMarkup(<MemoryRouter><ErrorNotice error={errorText(new ApiClientError('Lỗi yêu cầu.', status))}/></MemoryRouter>)
}

describe('error notice login link', () => {
  it('shows a login link for HTTP 401', () => expect(renderError(401)).toContain('href="/login"'))
  it.each([400, 403, 404, 500, 503])('does not show a login link for HTTP %s', status => {
    expect(renderError(status)).not.toContain('href="/login"')
  })
})
