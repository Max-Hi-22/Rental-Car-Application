import { Route } from 'react-router-dom'
import { Guard } from '../account/components/accountUi'
import { BookingCheckoutPage } from './pages/BookingCheckoutPage'
import { BookingListPage } from './pages/BookingListPage'
import { BookingDetailPage } from './pages/BookingDetailPage'
import { BookingAdminExceptionsPage, BookingAdminReviewsPage } from './pages/BookingAdminPages'
import { PromotionRedemptionsPage } from '../promotion/redemptions/PromotionRedemptionsPage'
// Insert {bookingRoutes} within the existing layout Route, not <BookingRoutes/>.
// Account's AuthGuard/RoleGuard should wrap these routes during integration.
export const bookingRoutes = <>
  <Route path="booking/checkout/:vehicleId" element={<BookingCheckoutPage/>}/>
  <Route path="my-bookings" element={<BookingListPage key="renter" view="renter"/>}/>
  <Route path="my-bookings/:bookingId" element={<BookingDetailPage key="renter" view="renter"/>}/>
  <Route path="owner/bookings" element={<BookingListPage key="owner" view="owner"/>}/>
  <Route path="owner/bookings/:bookingId" element={<BookingDetailPage key="owner" view="owner"/>}/>
  <Route path="admin/bookings" element={<BookingListPage key="admin" view="admin"/>}/>
  <Route path="admin/bookings/:bookingId" element={<BookingDetailPage key="admin" view="admin"/>}/>
  <Route path="admin/booking-exceptions" element={<BookingAdminExceptionsPage/>}/>
  <Route path="admin/reviews" element={<BookingAdminReviewsPage/>}/>
  <Route path="owner/promotions/:promotionId/redemptions" element={<Guard owner><PromotionRedemptionsPage key="owner" view="owner"/></Guard>}/>
  <Route path="admin/promotions/:promotionId/redemptions" element={<Guard admin><PromotionRedemptionsPage key="admin" view="admin"/></Guard>}/>
</>
