import { Route } from 'react-router-dom'
import { Guard } from '../account/components/accountUi'
import { BookingCheckoutPage } from './pages/BookingCheckoutPage'
import { BookingListPage } from './pages/BookingListPage'
import { BookingDetailPage } from './pages/BookingDetailPage'
import { BookingAdminExceptionsPage, BookingAdminReviewsPage } from './pages/BookingAdminPages'
import { PromotionRedemptionsPage } from '../promotion/redemptions/PromotionRedemptionsPage'
// Insert {bookingRoutes} within the existing layout Route, not <BookingRoutes/>.
export const bookingRoutes = <>
  <Route path="booking/checkout/:vehicleId" element={<BookingCheckoutPage/>}/>
  <Route path="my-bookings" element={<Guard><BookingListPage key="renter" view="renter"/></Guard>}/>
  <Route path="my-bookings/:bookingId" element={<Guard><BookingDetailPage key="renter" view="renter"/></Guard>}/>
  <Route path="owner/bookings" element={<Guard owner><BookingListPage key="owner" view="owner"/></Guard>}/>
  <Route path="owner/bookings/:bookingId" element={<Guard owner><BookingDetailPage key="owner" view="owner"/></Guard>}/>
  <Route path="admin/bookings" element={<Guard admin><BookingListPage key="admin" view="admin"/></Guard>}/>
  <Route path="admin/bookings/:bookingId" element={<Guard admin><BookingDetailPage key="admin" view="admin"/></Guard>}/>
  <Route path="admin/booking-exceptions" element={<Guard admin><BookingAdminExceptionsPage/></Guard>}/>
  <Route path="admin/reviews" element={<Guard admin><BookingAdminReviewsPage/></Guard>}/>
  <Route path="owner/promotions/:promotionId/redemptions" element={<Guard owner><PromotionRedemptionsPage key="owner" view="owner"/></Guard>}/>
  <Route path="admin/promotions/:promotionId/redemptions" element={<Guard admin><PromotionRedemptionsPage key="admin" view="admin"/></Guard>}/>
</>
