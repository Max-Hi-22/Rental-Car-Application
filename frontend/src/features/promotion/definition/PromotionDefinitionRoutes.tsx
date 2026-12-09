import { Route } from 'react-router-dom'
import { PromotionDetailPage, PromotionEditPage, PromotionListPage } from './PromotionDefinitionPages'

export const promotionDefinitionRoutes = <>
  <Route path="owner/promotions" element={<PromotionListPage key="owner" view="owner"/>}/>
  <Route path="owner/promotions/new" element={<PromotionEditPage key="owner-new" view="owner" create/>}/>
  <Route path="owner/promotions/:promotionId" element={<PromotionDetailPage key="owner-detail" view="owner"/>}/>
  <Route path="owner/promotions/:promotionId/edit" element={<PromotionEditPage key="owner-edit" view="owner"/>}/>
  <Route path="admin/promotions" element={<PromotionListPage key="admin" view="admin"/>}/>
  <Route path="admin/promotions/new" element={<PromotionEditPage key="admin-new" view="admin" create/>}/>
  <Route path="admin/promotions/:promotionId" element={<PromotionDetailPage key="admin-detail" view="admin"/>}/>
  <Route path="admin/promotions/:promotionId/edit" element={<PromotionEditPage key="admin-edit" view="admin"/>}/>
</>
